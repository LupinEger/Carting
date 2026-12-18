using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    /// <summary>
    /// Быстрый перезапуск без выхода из Play Mode: R возвращает картинг на старт линии,
    /// обнуляет скорость и обороты двигателя и счёт круга, а сбитые покрышки и конусы
    /// ставит на места.
    /// </summary>
    public sealed class KartReset : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;
        [SerializeField] private KartEngine _engine;
        [Tooltip("Необязательно: трасса из контрольных точек — её счёт тоже обнуляется.")]
        [SerializeField] private GateCourse _course;

        // Сбиваемые предметы у трассы (покрышки, конусы): R возвращает их на места.
        private KnockableProp[] _props;

        private Vector3 _startPosition;
        private Quaternion _startRotation;

        private void Awake()
        {
            // Где картинг стоит в сцене — это и есть старт.
            _startPosition = _body.position;
            _startRotation = _body.rotation;
            _props = FindObjectsByType<KnockableProp>(FindObjectsSortMode.None);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                Restart();
        }

        public void Restart()
        {
            // Двигаем физическое тело (а не transform): иначе интерполяция вернёт его обратно.
            _body.position = _startPosition;
            _body.rotation = _startRotation;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _engine.Reset();

            if (_course != null) _course.ResetCourse();

            // Сбитые покрышки и конусы — обратно на места.
            foreach (KnockableProp prop in _props) prop.Restore();
        }
    }
}
