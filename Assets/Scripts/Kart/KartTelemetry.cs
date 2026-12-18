using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Телеметрия картинга: скорость, rpm, момент, Fx задней оси, Fy передней оси, v_lat колёс.
    /// Телеметрия только ЧИТАЕТ состояние модели и ничего в ней не меняет.
    /// </summary>
    public sealed class KartTelemetry : MonoBehaviour
    {
        [SerializeField] private KartController _kart;
        [Tooltip("Необязательно: круговая трасса из контрольных точек, если она есть в сцене.")]
        [SerializeField] private GateCourse _course;

        private void OnGUI()
        {
            WheelState[] w = _kart.Wheels;

            // 4. Продольная сила задней оси: тяга двух ведущих колёс.
            float rearFx = w[KartController.RearLeft].Fx + w[KartController.RearRight].Fx;
            // 5. Боковая сила передней оси: ею картинг поворачивает.
            float frontFy = w[KartController.FrontLeft].Fy + w[KartController.FrontRight].Fy;
            // 1. Скорость.
            float speed = _kart.ForwardSpeed;
            KartEngine engine = _kart.Engine;

            // Счёт круга — если трасса подключена.
            string course = _course != null
                ? $"\nКонтрольные точки: {_course.Passed}/{_course.Total}   Время: {_course.Elapsed:0.0} с" +
                  (_course.Finished ? "   <b>КРУГ ПРОЙДЕН</b>" : "")
                : "";

            HudDrawer.Draw(
                $"Скорость: {speed:0.0} м/с ({speed * 3.6f:0} км/ч)\n" +
                $"RPM: {engine.CurrentRpm:0} / {engine.MaxRpm:0}   Момент: {_kart.EngineTorque:0} Н·м\n" +
                $"Fx задней оси: {rearFx:0} Н   Fy передней оси: {frontFy:0} Н\n" +
                $"v_lat колёс (FL FR RL RR): {w[0].VLat:0.0}  {w[1].VLat:0.0}  {w[2].VLat:0.0}  {w[3].VLat:0.0} м/с\n" +
                $"Ручник: {(_kart.HandbrakeActive ? "<b>ВКЛ</b>" : "выкл")}" + course);
        }
    }
}
