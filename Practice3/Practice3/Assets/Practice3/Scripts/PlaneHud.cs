using UnityEngine;

namespace SimulationCourse.Practice3
{
    // Только отображение: не меняет силы, команды или ориентацию самолёта.
    public sealed class PlaneHud : MonoBehaviour
    {
        public PlaneTelemetry Data;
        public PlaneController Controller;
        private GUIStyle small, text, number, title;
        private static Color Ink => new Color(0.035f, 0.085f, 0.12f, 0.94f);
        private static Color Accent => new Color(1f, 0.76f, 0.32f);
        private static Color Cyan => new Color(0.46f, 0.91f, 0.91f);

        // Создаём стиль один раз в контексте отрисовки.
        private GUIStyle MakeStyle(int size, Color color, bool bold = false)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal };
            s.normal.textColor = color; return s;
        }
        // Подложка или шкала: восстанавливаем цвет GUI после рисования.
        private static void Box(float x, float y, float w, float h, Color color)
        {
            Color old = GUI.color; GUI.color = color; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = old;
        }
        private static void Label(float x, float y, float w, string value, GUIStyle style) =>
            GUI.Label(new Rect(x, y, w, 36), value, style);

        // Семь обязательных групп телеметрии и индикатор срыва в масштабируемом макете.
        private void OnGUI()
        {
            if (small == null)
            {
                small = MakeStyle(13, new Color(0.7f, 0.81f, 0.84f)); text = MakeStyle(17, Color.white);
                number = MakeStyle(29, Color.white, true); title = MakeStyle(22, Color.white, true);
            }
            Matrix4x4 old = GUI.matrix;
            float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float w = Screen.width / s, h = Screen.height / s;
            Box(20, 20, 284, 256, Ink); Box(20, 20, 284, 3, Accent);
            Label(36, 32, 255, "ПРАКТИКА 03   /   АЭРОДИНАМИКА", small);
            Label(36, 55, 250, "Кукурузник", title);
            Label(36, 92, 250, $"{Data.Speed * 3.6f:0} км/ч", number);
            Label(36, 130, 250, $"{Data.Speed:0.0} м/с  ·  Высота {Data.Altitude:0.0} м", text);
            Label(36, 162, 250, $"Угол атаки   {Data.AngleOfAttack:+0.0;-0.0;0.0}°", text);
            Label(36, 193, 250, $"Тяга   {Controller.Engine.Thrust / 1000f:0.00} кН", text);
            Label(36, 224, 250, $"Вертикальная   {Data.VerticalSpeed:+0.0;-0.0;0.0} м/с", text);
            Box(w - 234, 20, 214, 218, Ink); Box(w - 234, 20, 214, 3, Cyan);
            Label(w - 218, 34, 190, "ОРИЕНТАЦИЯ / НАГРУЗКА", small);
            Label(w - 218, 65, 190, $"Крен       {Data.Bank:+0.0;-0.0;0.0}°", text);
            Label(w - 218, 96, 190, $"Тангаж    {Data.Pitch:+0.0;-0.0;0.0}°", text);
            Label(w - 218, 127, 190, $"Курс        {Mathf.RoundToInt(Data.Heading) % 360:000}°", text);
            Label(w - 218, 158, 190, $"Перегрузка   {Data.LoadFactor:0.00} g", text);
            Label(w - 218, 191, 190, $"Газ   {Controller.Engine.Throttle * 100:0} %", text);
            Box(w - 218, 224, 180 * Controller.Engine.ActualThrottle, 3, Accent);
            // Предупреждение включается по критическому углу крыла, а не только по снижению.
            string status = Data.Stalled ? "СВАЛИВАНИЕ — НОС ВНИЗ И ГАЗ"
                : Data.Altitude < 1.1f ? "РАЗБЕГ: 90–100 КМ/Ч → S НА СЕБЯ" : "ПОЛЁТ / УПРАВЛЕНИЕ ПОВЕРХНОСТЯМИ";
            if (!string.IsNullOrEmpty(Controller.Demonstration)) status = Controller.Demonstration + "  ·  " + status;
            Box((w - 850) / 2, h - 102, 850, 82, Ink);
            Box((w - 850) / 2, h - 102, 4, 82, Data.Stalled ? new Color(1, 0.3f, 0.18f) : Accent);
            Label((w - 850) / 2 + 17, h - 94, 820, status, text);
            Label((w - 850) / 2 + 17, h - 62, 820, "S / W  на себя / от себя     A / D  крен     Q / E  рыскание     Shift / Ctrl  газ", small);
            Label((w - 850) / 2 + 17, h - 41, 820, "Газ сохраняется после отпускания клавиш     V  камера     R  новый вылет", small);
            GUI.matrix = old;
        }
    }
}
