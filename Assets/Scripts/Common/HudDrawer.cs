using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Общая текстовая панель в левом верхнем углу экрана (через OnGUI).
    /// Ею пользуются телеметрии всех машин: самолёта, картинга и других.
    /// </summary>
    public static class HudDrawer
    {
        private static GUIStyle _style;

        /// <summary>Рисует панель с текстом. Поддерживает разметку: например, <b>жирный</b> или <color=red>красный</color>.</summary>
        public static void Draw(string text)
        {
            // Стиль создаём один раз, а размер шрифта и отступы обновляем каждый кадр:
            // разрешение экрана может измениться.
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    richText = true,
                    normal = { textColor = Color.white }
                };
            }

            _style.fontSize = Mathf.Max(14, Screen.height / 45);
            _style.padding = new RectOffset(12, 12, 8, 8);

            var content = new GUIContent(text);
            Vector2 size = _style.CalcSize(content);
            GUI.Box(new Rect(10, 10, size.x, size.y), content, _style);
        }
    }
}
