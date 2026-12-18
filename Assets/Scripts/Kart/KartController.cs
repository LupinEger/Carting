using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    /// <summary>
    /// Шасси картинга: вес по осям, руль, силы шин с фрикционным кругом, ручник.
    /// Колёса — четыре точки; опорную реакцию держит коллайдер корпуса без трения,
    /// а всё сцепление с дорогой создают наши силы шин.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KartController : MonoBehaviour
    {
        // Индексы колёс в массивах нормальных сил и состояний шин.
        public const int FrontLeft = 0;
        public const int FrontRight = 1;
        public const int RearLeft = 2;
        public const int RearRight = 3;

        [Header("Physics")]
        [SerializeField] private float _gravity = 9.81f;

        [Header("Wheel attachment points")]
        [Tooltip("Точки колёс: пустые объекты на уровне земли там, где шина касается дороги.")]
        [SerializeField] private Transform _frontLeftWheel;
        [SerializeField] private Transform _frontRightWheel;
        [SerializeField] private Transform _rearLeftWheel;
        [SerializeField] private Transform _rearRightWheel;

        [Tooltip("Низкий центр масс не даёт картингу переворачиваться в поворотах.")]
        [SerializeField] private Vector3 _centerOfMass = new Vector3(0f, 0.15f, 0f);

        [Header("Weight distribution")]
        [Tooltip("Доля веса на передней оси: у картинга двигатель и водитель сзади, поэтому спереди меньше половины.")]
        [Range(0f, 1f)]
        [SerializeField] private float _frontAxleShare = 0.45f;

        [Header("Steering")]
        [Tooltip("Максимальный угол поворота передних колёс, градусы.")]
        [SerializeField] private float _maxSteerAngle = 30f;

        [Tooltip("Скорость поворота руля, 1/с: руль доходит от нуля до упора за 1 / скорость секунд.")]
        [SerializeField, Min(0f)] private float _steerSpeed = 3.5f;

        [Tooltip("Скорость возврата руля в ноль, когда водитель его отпустил, 1/с.")]
        [SerializeField, Min(0f)] private float _steerReturnSpeed = 6f;

        [Header("Input (New Input System)")]
        [Tooltip("Действие Move из KartControls: x — руль, y — газ/тормоз.")]
        [SerializeField] private InputActionReference _moveActionRef;
        [Tooltip("Действие Handbrake из KartControls: ручник.")]
        [SerializeField] private InputActionReference _handbrakeActionRef;

        [Header("Engine & drivetrain")]
        [SerializeField] private KartEngine _engine;
        [Tooltip("Передаточное число от коленвала к колёсам.")]
        [SerializeField] private float _gearRatio = 12f;
        [Tooltip("КПД трансмиссии: часть момента теряется в цепи и подшипниках.")]
        [SerializeField] private float _drivetrainEfficiency = 0.9f;
        [Tooltip("Радиус колеса, м: момент делится на него, чтобы получить силу.")]
        [SerializeField] private float _wheelRadius = 0.3f;

        [Header("Tyres")]
        [Tooltip("Коэффициент трения шины μ: предел силы = μ·N.")]
        [SerializeField] private float _frictionCoefficient = 1.0f;
        [Tooltip("Боковая жёсткость передних шин Cα, Н·с/м.")]
        [SerializeField] private float _frontLateralStiffness = 400f;
        [Tooltip("Боковая жёсткость задних шин Cα, Н·с/м: задняя ось чуть цепче, иначе корму сносит.")]
        [SerializeField] private float _rearLateralStiffness = 500f;
        [Tooltip("Сопротивление качению: сила на 1 м/с продольной скорости, Н·с/м на колесо.")]
        [SerializeField] private float _rollingResistance = 2f;
        [Tooltip("Сила тормоза на колесо, Н.")]
        [SerializeField] private float _brakeForce = 500f;

        [Header("Handbrake")]
        [Tooltip("Сопротивление качению ЗАДНИХ колёс при зажатом ручнике, Н·с/м на колесо.")]
        [SerializeField] private float _handbrakeRollingResistance = 40f;

        private Rigidbody _rb;
        private Quaternion _frontLeftInitialLocalRot;
        private Quaternion _frontRightInitialLocalRot;

        // Статические нормальные силы на колёсах (считаются один раз в Awake).
        private readonly float[] _normalForce = new float[4];
        // Силы и скорости шин за последний физический шаг — их читает телеметрия.
        private readonly WheelState[] _wheels = new WheelState[4];

        private float _throttleInput;   // -1..1
        private float _steerInput;      // -1..1
        private bool _handbrake;

        /// <summary>Состояние четырёх шин за последний шаг (FL, FR, RL, RR).</summary>
        public WheelState[] Wheels => _wheels;

        /// <summary>Скорость вдоль корпуса, м/с (положительная — вперёд).</summary>
        public float ForwardSpeed { get; private set; }

        /// <summary>Момент двигателя за последний шаг, Н·м.</summary>
        public float EngineTorque { get; private set; }

        /// <summary>Зажат ли ручник.</summary>
        public bool HandbrakeActive => _handbrake;

        /// <summary>Двигатель картинга.</summary>
        public KartEngine Engine => _engine;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            // Центр масс задаём вручную: ниже, чем получается по геометрии коллайдера.
            _rb.centerOfMass = _centerOfMass;
            // Начальный поворот передних колёс запоминаем: поворот руля — добавка к нему.
            _frontLeftInitialLocalRot = _frontLeftWheel.localRotation;
            _frontRightInitialLocalRot = _frontRightWheel.localRotation;
            ComputeStaticWheelLoads();
        }

        private void OnEnable()
        {
            // Действия в ассете сами не включаются — включаем и выключаем их вместе с компонентом.
            _moveActionRef.action.Enable();
            _handbrakeActionRef.action.Enable();
        }

        private void OnDisable()
        {
            _moveActionRef.action.Disable();
            _handbrakeActionRef.action.Disable();
        }

        private void Update()
        {
            // Ввод и визуальный поворот колёс — кадровая часть, поэтому в Update, а не в FixedUpdate.
            ReadInput();
            RotateFrontWheels();
        }

        private void FixedUpdate()
        {
            // Скорость центра масс вдоль корпуса — её передаём двигателю.
            ForwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);

            // Двигатель вызываем ОДИН раз за шаг: до подсчёта сил колёс.
            EngineTorque = _engine.Simulate(Mathf.Max(0f, _throttleInput), ForwardSpeed, _gearRatio, _wheelRadius, Time.fixedDeltaTime);

            // Момент на одно ведущее колесо (два задних): через передачу, с КПД, поровну.
            float wheelTorque = EngineTorque * _gearRatio * _drivetrainEfficiency * 0.5f;
            // Тормозит только отрицательная часть «газа/тормоза»; заднего хода в модели нет.
            float brake = Mathf.Max(0f, -_throttleInput);

            ApplyWheelForces(FrontLeft, _frontLeftWheel, 0f, brake, _frontLateralStiffness, _rollingResistance);
            ApplyWheelForces(FrontRight, _frontRightWheel, 0f, brake, _frontLateralStiffness, _rollingResistance);

            // Ручник блокирует задние колёса: боковая жёсткость падает до нуля, качение — сильно тормозит.
            float rearStiffness = _handbrake ? 0f : _rearLateralStiffness;
            float rearRolling = _handbrake ? _handbrakeRollingResistance : _rollingResistance;
            ApplyWheelForces(RearLeft, _rearLeftWheel, wheelTorque, brake, rearStiffness, rearRolling);
            ApplyWheelForces(RearRight, _rearRightWheel, wheelTorque, brake, rearStiffness, rearRolling);
        }

        /// <summary>
        /// Вес по осям: полный вес делится между осями параметром frontAxleShare,
        /// на каждом колесе — половина веса своей оси. Перераспределение веса при разгоне
        /// и в поворотах в модель не входит, поэтому силы считаются один раз.
        /// </summary>
        private void ComputeStaticWheelLoads()
        {
            float totalWeight = _rb.mass * _gravity;
            float frontWeight = totalWeight * _frontAxleShare;
            float rearWeight = totalWeight * (1f - _frontAxleShare);

            _normalForce[FrontLeft] = frontWeight * 0.5f;
            _normalForce[FrontRight] = frontWeight * 0.5f;
            _normalForce[RearLeft] = rearWeight * 0.5f;
            _normalForce[RearRight] = rearWeight * 0.5f;
        }

        private void ReadInput()
        {
            Vector2 move = _moveActionRef.action.ReadValue<Vector2>();

            // Руль не прыгает к целевому положению, а поворачивается к нему с конечной скоростью — как руки
            // водителя. От нуля к упору руль идёт со скоростью _steerSpeed, обратно к нулю — быстрее.
            // Короткое нажатие клавиши даёт небольшой угол: так рулём можно дозировать поворот.
            float steerTarget = Mathf.Clamp(move.x, -1f, 1f);   // x — руль: -1 влево, +1 вправо
            bool awayFromCentre = steerTarget * _steerInput >= 0f && Mathf.Abs(steerTarget) > Mathf.Abs(_steerInput);
            float steerRate = awayFromCentre ? _steerSpeed : _steerReturnSpeed;
            _steerInput = Mathf.MoveTowards(_steerInput, steerTarget, steerRate * Time.deltaTime);

            _throttleInput = Mathf.Clamp(move.y, -1f, 1f);    // y — газ/тормоз: +1 вперёд, -1 тормоз
            _handbrake = _handbrakeActionRef.action.IsPressed();
        }

        /// <summary>Поворачивает точки передних колёс на угол δ = δmax · руль. Визуальные колёса — их дети.</summary>
        private void RotateFrontWheels()
        {
            Quaternion steer = Quaternion.Euler(0f, _maxSteerAngle * _steerInput, 0f);
            _frontLeftWheel.localRotation = _frontLeftInitialLocalRot * steer;
            _frontRightWheel.localRotation = _frontRightInitialLocalRot * steer;
        }

        /// <summary>
        /// Силы одной шины: скорость точки колеса → v_long и v_lat → тяга, сопротивление качению,
        /// тормоз, боковая сила → фрикционный круг → сила прикладывается в точке колеса.
        /// </summary>
        /// <param name="index">Индекс колеса: нужен, чтобы взять его нормальную силу N.</param>
        /// <param name="wheel">Точка колеса (Transform).</param>
        /// <param name="driveTorque">Момент от двигателя на это колесо, Н·м (у передних — 0).</param>
        /// <param name="brake">Нажатие тормоза 0..1.</param>
        /// <param name="lateralStiffness">Боковая жёсткость шины Cα, Н·с/м.</param>
        /// <param name="rollingResistance">Сопротивление качению этой шины, Н·с/м.</param>
        private void ApplyWheelForces(int index, Transform wheel, float driveTorque, float brake,
            float lateralStiffness, float rollingResistance)
        {
            Vector3 position = wheel.position;
            // Скорость именно ЭТОЙ точки, а не центра масс: при повороте корпуса у колеса на борту
            // есть своя добавка к скорости (ω × r).
            Vector3 velocity = _rb.GetPointVelocity(position);

            // Раскладываем скорость в осях колеса: вперёд вдоль колеса и вбок.
            float vLong = Vector3.Dot(velocity, wheel.forward);
            float vLat = Vector3.Dot(velocity, wheel.right);

            float fx = driveTorque / _wheelRadius;                       // тяга двигателя (момент / радиус)
            fx += -rollingResistance * vLong;                            // сопротивление качению (линейное)
            fx += -Mathf.Clamp(vLong, -1f, 1f) * _brakeForce * brake;    // тормоз: против скорости, у остановки плавно
            float fy = -lateralStiffness * vLat;                         // боковая сила шины: против скольжения

            // Фрикционный круг: √(Fx² + Fy²) ≤ μ·N. Тяга и боковая сила делят один запас сцепления.
            // Если вектор длиннее — обрезаем его по длине, сохраняя направление.
            Vector2 force = Vector2.ClampMagnitude(new Vector2(fx, fy), _frictionCoefficient * _normalForce[index]);

            // Сила прикладывается там, где шина касается земли, вдоль осей колеса.
            _rb.AddForceAtPosition(wheel.forward * force.x + wheel.right * force.y, position, ForceMode.Force);
            _wheels[index] = new WheelState { VLong = vLong, VLat = vLat, Fx = force.x, Fy = force.y };
        }
    }
}
