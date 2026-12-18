using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Камера, едущая за картингом: держится позади по курсу, не наклоняется вместе с корпусом
    /// и смотрит чуть вперёд.
    /// </summary>
    public sealed class KartCamera : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Rigidbody _body;

        [Tooltip("Положение камеры относительно картинга в осях курса: позади (−Z) и выше (+Y).")]
        [SerializeField] private Vector3 _offset = new Vector3(0f, 2.1f, -4.8f);

        [Tooltip("На сколько метров камера дополнительно отстаёт на каждый м/с скорости.")]
        [SerializeField, Min(0f)] private float _distancePerSpeed = 0.05f;

        [Tooltip("Скорость, с которой камера догоняет картинг, 1/с.")]
        [SerializeField, Min(0f)] private float _followSpeed = 6f;

        [Tooltip("Скорость поворота взгляда, 1/с.")]
        [SerializeField, Min(0f)] private float _lookSpeed = 8f;

        [Tooltip("Точка, на которую смотрит камера, — вперёд от картинга на это расстояние, м.")]
        [SerializeField] private float _lookAhead = 6f;

        private void LateUpdate()
        {
            if (_target == null) return;

            // Курс — куда направлен корпус в горизонтальной плоскости.
            Vector3 heading = _target.forward;
            heading.y = 0f;
            if (heading.sqrMagnitude < 1e-4f) return;
            Quaternion course = Quaternion.LookRotation(heading.normalized);

            float speed = _body != null ? _body.linearVelocity.magnitude : 0f;
            Vector3 desiredPosition = _target.position + course * (_offset + Vector3.back * (_distancePerSpeed * speed));
            desiredPosition.y = Mathf.Max(desiredPosition.y, 1.2f);   // не проваливаться под землю

            // Экспоненциальное сглаживание: шаг зависит от времени кадра, поэтому не зависит от FPS.
            transform.position = Vector3.Lerp(transform.position, desiredPosition, 1f - Mathf.Exp(-_followSpeed * Time.deltaTime));

            Vector3 lookTarget = _target.position + _target.forward * _lookAhead;
            Quaternion look = Quaternion.LookRotation(lookTarget - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-_lookSpeed * Time.deltaTime));
        }
    }
}
