using UnityEngine;

namespace SimulationCourse.Practice2
{
    // Экранные панели: прогресс трассы, таймер, параметры полёта и подсказки управления.
    public sealed class DroneHud : MonoBehaviour
    {
        public DronePilot Pilot;
        public GateCourse Course;
        private GUIStyle title, big, body, small, right;
        private static readonly Color Ink = new Color(0.027f, 0.065f, 0.092f, 0.96f);
        private static readonly Color Accent = new Color(0.99f, 0.76f, 0.26f);
        private static readonly Color Cyan = new Color(0.35f, 0.89f, 0.99f);
        private static readonly Color Muted = new Color(0.69f, 0.79f, 0.84f);

        // Создаём стиль текста с нужным размером, цветом и начертанием.
        private static GUIStyle Style(int size, Color color, bool bold = false)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal };
            s.normal.textColor = color;
            return s;
        }
        // Рисуем одну текстовую строку в указанных координатах интерфейса.
        private static void Label(float x, float y, float width, string text, GUIStyle style) =>
            GUI.Label(new Rect(x, y, width, 42), text, style);
        // Рисуем цветной прямоугольник для фона панели или полоски прогресса.
        private static void Block(float x, float y, float w, float h, Color color)
        {
            Color saved = GUI.color; GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = saved;
        }
        // Unity вызывает метод для отрисовки интерфейса; данные берём у пилота и маршрута.
        private void OnGUI()
        {
            if (title == null)
            {
                title = Style(21, Color.white, true); big = Style(27, Color.white, true);
                body = Style(16, Color.white); small = Style(13, Muted);
                right = Style(15, Color.white, true); right.alignment = TextAnchor.UpperRight;
            }
            // Масштабируем макет 1280×720 под окно и в конце восстанавливаем GUI.matrix.
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale, height = Screen.height / scale;
            Block(20, 20, 264, 229, Ink); Block(20, 20, 264, 3, Cyan);
            Label(36, 32, 229, "ПРАКТИКА 02   /   ПОЛИГОН", small);
            Label(36, 54, 230, "Дрон сквозь рамки", title);
            Label(36, 92, 104, $"{Course.Passed:00} / {Course.Gates.Length:00}", big);
            Label(148, 94, 120, $"{Course.Elapsed:0.00} с", big);
            Label(36, 132, 120, "РАМКИ", small); Label(148, 132, 109, "ВРЕМЯ", small);
            for (int i = 0; i < Course.Gates.Length; i++)
                Block(37 + i * 37, 161, 30, 4, i < Course.Passed ? Cyan : i == Course.Passed ? Accent : Muted * 0.45f);
            Label(36, 177, 240, $"Касания: {Course.Contacts}   ·   Промахи: {Course.Faults}", body);
            Label(36, 208, 242, Pilot.Demo ? "ДЕМО  /  АВТОПРОЛЁТ"
                : Course.Demonstration ? "ЗАЕЗД НАЧАТ В ДЕМО" : "РУЧНОЕ УПРАВЛЕНИЕ", small);

            Block(width - 224, 20, 204, 145, Ink); Block(width - 224, 20, 204, 3, Pilot.AutoLevel.Assisted ? Cyan : Accent);
            Label(width - 219, 33, 183, Pilot.AutoLevel.Assisted ? "СТАБИЛИЗАЦИЯ: ВКЛ" : "СТАБИЛИЗАЦИЯ: ВЫКЛ", right);
            Label(width - 219, 67, 183, $"Высота   {Pilot.Body.position.y:0.0} м", right);
            Label(width - 219, 93, 183, $"Скорость   {Pilot.Body.linearVelocity.magnitude:0.0} м/с", right);
            Label(width - 219, 119, 183, $"Газ   {Pilot.Lift.Throttle * 100:0} %", right);
            if (Course.NextGate)
            {
                Vector3 delta = Course.NextGate.transform.position - Pilot.Body.position;
                Block(width - 224, 174, 204, 47, Ink);
                Label(width - 219, 186, 183, $"{delta.magnitude:0.0} м  /  ΔH {delta.y:+0.0;-0.0;0.0} м", right);
            }

            float panelWidth = Mathf.Min(width - 40, 860), bottomX = (width - panelWidth) * 0.5f;
            Block(bottomX, height - 101, panelWidth, 81, Ink);
            Block(bottomX, height - 101, 4, 81, Course.Finished ? Cyan : Accent);
            Label(bottomX + 16, height - 94, panelWidth - 28, Course.Notice, body);
            Label(bottomX + 16, height - 65, panelWidth - 28,
                "W/S  тангаж    A/D  крен    Q/E  рыскание    Space/Ctrl  вверх/вниз", small);
            Label(bottomX + 16, height - 43, panelWidth - 28,
                "T  стабилизация    V  камера    R  рестарт    P  демонстрация", small);
            GUI.matrix = previous;
        }
    }
}
