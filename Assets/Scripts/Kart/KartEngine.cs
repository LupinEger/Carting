using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Двигатель картинга: кривая момента M(rpm), инерция маховика, плавный газ и ограничитель оборотов.
    /// Двигатель — одно устройство: KartController вызывает Simulate ровно один раз за физический шаг.
    /// </summary>
    public sealed class KartEngine : MonoBehaviour
    {
        [Header("RPM settings")]
        [Tooltip("Обороты холостого хода: ниже них двигатель не опускается.")]
        [SerializeField] private float _idleRpm = 1000f;

        [Tooltip("Максимальные обороты: на них ограничитель сводит момент к нулю.")]
        [SerializeField] private float _maxRpm = 8000f;

        [Tooltip("Обороты, с которых начинает работать ограничитель (начало «красной зоны»).")]
        [SerializeField] private float _revLimiterRpm = 7500f;

        [Header("Torque curve")]
        [Tooltip("X = rpm, Y = максимальный момент при полном газе (Н·м).")]
        [SerializeField] private AnimationCurve _torqueCurve = new AnimationCurve(
            new Keyframe(1000f, 25f),
            new Keyframe(3000f, 38f),
            new Keyframe(5000f, 40f),
            new Keyframe(6500f, 35f),
            new Keyframe(8000f, 15f));

        [Header("Inertia & response")]
        [Tooltip("Момент инерции маховика J, кг·м²: чем больше, тем медленнее меняются обороты.")]
        [SerializeField] private float _flywheelInertia = 0.2f;

        [Tooltip("Скорость отклика газа, 1/с: от 0 до полного газа за 1/response секунд.")]
        [SerializeField] private float _throttleResponse = 5f;

        [Header("Losses & load")]
        [Tooltip("Внутренние потери: момент трения на 1 оборот, Н·м/rpm.")]
        [SerializeField] private float _engineFrictionCoeff = 0.003f;

        [Tooltip("Нагрузка от машины: добавка к моменту на 1 м/с скорости, Н·м/(м/с).")]
        [SerializeField] private float _loadTorqueCoeff = 1f;

        // 60 / (2π·J): множитель, переводящий момент в скорость изменения оборотов.
        private float _invInertiaFactor;

        /// <summary>Текущие обороты двигателя.</summary>
        public float CurrentRpm { get; private set; }

        /// <summary>Момент на коленвале за последний шаг, Н·м.</summary>
        public float CurrentTorque { get; private set; }

        /// <summary>Сглаженный газ 0..1 (педаль не действует мгновенно).</summary>
        public float SmoothedThrottle { get; private set; }

        /// <summary>Коэффициент ограничителя: 1 — работает, 0 — момент отсечён.</summary>
        public float RevLimiterFactor { get; private set; } = 1f;

        /// <summary>Максимальные обороты.</summary>
        public float MaxRpm => _maxRpm;

        private void Awake()
        {
            CurrentRpm = _idleRpm;
            _invInertiaFactor = 60f / (2f * Mathf.PI * Mathf.Max(_flywheelInertia, 0.0001f));
        }

        /// <summary>
        /// Один шаг двигателя. Вызывать ровно один раз за FixedUpdate — второй вызов за тот же шаг
        /// «прожил» бы ещё один шаг интегрирования, и обороты росли бы быстрее.
        /// Возвращает момент на коленвале, Н·м.
        /// </summary>
        /// <param name="throttleInput">Газ 0..1.</param>
        /// <param name="forwardSpeed">Скорость машины вдоль корпуса, м/с.</param>
        /// <param name="gearRatio">Передаточное число от коленвала к колёсам.</param>
        /// <param name="wheelRadius">Радиус колеса, м.</param>
        /// <param name="deltaTime">Шаг физики, с.</param>
        public float Simulate(float throttleInput, float forwardSpeed, float gearRatio, float wheelRadius, float deltaTime)
        {
            // 1. Плавный газ: педаль двигается к цели с постоянной скоростью.
            float targetThrottle = Mathf.Clamp01(throttleInput);
            SmoothedThrottle = Mathf.MoveTowards(SmoothedThrottle, targetThrottle, _throttleResponse * deltaTime);

            // 2. Ограничитель оборотов.
            UpdateRevLimiterFactor();

            // 3. Моменты, действующие на коленвал.
            //    Момент двигателя берётся из кривой по ТЕКУЩИМ оборотам и умножается на газ и ограничитель.
            float driveTorque = _torqueCurve.Evaluate(CurrentRpm) * SmoothedThrottle * RevLimiterFactor;
            //    Внутреннее трение растёт с оборотами (на 5000 rpm это 15 Н·м).
            float frictionTorque = _engineFrictionCoeff * CurrentRpm;
            //    Условная нагрузка от машины: сцепления нет, поэтому сопротивление движению учитываем так.
            float loadTorque = _loadTorqueCoeff * Mathf.Abs(forwardSpeed);

            // 4. Уравнение вращения: J·dω/dt = M_drive − M_friction − M_load.
            //    Явный метод Эйлера: к оборотам прибавляем скорость их изменения, умноженную на шаг.
            float netTorque = driveTorque - frictionTorque - loadTorque;
            CurrentRpm += netTorque * _invInertiaFactor * deltaTime;

            // 5. Сцепления нет: двигатель не может крутиться медленнее колёс.
            //    Обороты колеса = путь за оборот (2π·r); через передачу они переходят в обороты двигателя.
            float wheelRpm = Mathf.Abs(forwardSpeed) / Mathf.Max(wheelRadius, 0.0001f) * 60f / (2f * Mathf.PI);
            CurrentRpm = Mathf.Clamp(Mathf.Max(CurrentRpm, wheelRpm * gearRatio), _idleRpm, _maxRpm);

            CurrentTorque = driveTorque;
            return CurrentTorque;
        }

        /// <summary>
        /// Коэффициент ограничителя: 1 до rpm_lim, линейно падает до 0 к rpm_max.
        /// </summary>
        private void UpdateRevLimiterFactor()
        {
            if (CurrentRpm <= _revLimiterRpm)
            {
                RevLimiterFactor = 1f;
                return;
            }

            if (CurrentRpm >= _maxRpm)
            {
                RevLimiterFactor = 0f;
                return;
            }

            float t = (CurrentRpm - _revLimiterRpm) / (_maxRpm - _revLimiterRpm);
            RevLimiterFactor = 1f - t;
        }

        /// <summary>Сброс после возврата картинга на старт: обороты холостого хода, газ и момент нулевые.</summary>
        public void Reset()
        {
            CurrentRpm = _idleRpm;
            CurrentTorque = 0f;
            SmoothedThrottle = 0f;
            RevLimiterFactor = 1f;
        }
    }
}
