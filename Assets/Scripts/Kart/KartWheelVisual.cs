using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Вращает визуальное колесо: угол поворота за кадр = путь / радиус. Колесо крутится вокруг
    /// собственной оси (локальная ось Y цилиндра), поэтому рядом видны ступица и спицы.
    /// </summary>
    public sealed class KartWheelVisual : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;
        [Tooltip("Радиус колеса, м.")]
        [SerializeField, Min(0.01f)] private float _radius = 0.3f;

        private void Update()
        {
            // Скорость точки колеса вдоль колеса (колесо может быть повёрнуто рулём).
            Vector3 velocity = _body.GetPointVelocity(transform.parent.position);
            float forwardSpeed = Vector3.Dot(velocity, transform.parent.forward);

            // При качении вперёд верх колеса движется вперёд. Ось цилиндра (локальная Y) смотрит
            // вдоль оси колеса в другую сторону, поэтому знак «минус».
            float angleDegrees = forwardSpeed / _radius * Mathf.Rad2Deg * Time.deltaTime;
            transform.Rotate(0f, -angleDegrees, 0f, Space.Self);
        }
    }
}
