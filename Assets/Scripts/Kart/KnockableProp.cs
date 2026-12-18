using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Предмет у трассы, который можно сбить ударом: стопка покрышек или конус.
    /// Движет предмет обычный Rigidbody: пока его никто не трогает, он спит на месте,
    /// а при столкновении Unity сам считает удар, и предмет отлетает.
    /// Скрипт только запоминает, где предмет стоял в начале, и возвращает его туда
    /// вместе с перезапуском по клавише R (см. KartReset).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KnockableProp : MonoBehaviour
    {
        private Rigidbody _body;
        private Vector3 _startPosition;
        private Quaternion _startRotation;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            // Где предмет стоит в сцене — это и есть его место.
            _startPosition = _body.position;
            _startRotation = _body.rotation;
        }

        /// <summary>Вернуть предмет на стартовое место и остановить.</summary>
        public void Restore()
        {
            // Двигаем физическое тело (а не transform): иначе интерполяция вернёт его обратно.
            _body.position = _startPosition;
            _body.rotation = _startRotation;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
        }
    }
}
