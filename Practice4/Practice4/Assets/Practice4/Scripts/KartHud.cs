using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse.Practice4
{
    // Телеметрия и настройки. Ползунки меняют только runtime-копию KartConfig.
    public sealed class KartHud : MonoBehaviour
    {
        public KartController Kart;
        public bool Settings;
        private GUIStyle title, number, text, small, warning;
        private static Color Ink => new Color(0.035f, 0.06f, 0.10f, 0.95f);
        private static Color Cyan => new Color(0.4f, 0.91f, 0.92f);
        private static Color Pink => new Color(1f, 0.46f, 0.64f);

        // Tab показывает настройку сцепления и двигателя без изменения исходного ассета.
        private void Update() { if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) Settings = !Settings; }
        private static GUIStyle Style(int size, Color color, bool bold = false)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal };
            s.normal.textColor = color; return s;
        }
        private static void Panel(float x, float y, float w, float h, Color color)
        {
            Color old = GUI.color; GUI.color = color; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = old;
        }
        private static void Label(float x, float y, float w, string value, GUIStyle style) => GUI.Label(new Rect(x, y, w, 36), value, style);

        // Шкалы показывают использованную долю μN, а v_lat — реальную боковую скорость каждой точки.
        private void OnGUI()
        {
            if (title == null)
            {
                title = Style(22, Color.white, true); number = Style(31, Color.white, true);
                text = Style(16, Color.white); small = Style(13, new Color(0.71f, 0.80f, 0.84f)); warning = Style(16, Pink, true);
            }
            Matrix4x4 old = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = Screen.height / scale;
            Panel(20, 20, 285, 250, Ink); Panel(20, 20, 285, 3, Pink);
            Label(36, 31, 255, "ПРАКТИКА 04  /  KART LAB", small);
            Label(36, 53, 250, "Сцепление решает", title);
            Label(36, 91, 250, $"{Kart.Speed * 3.6f:0} км/ч", number);
            Label(36, 132, 250, $"{Kart.Speed:0.0} м/с  ·  {Kart.Engine.Rpm:0} RPM", text);
            Label(36, 164, 250, $"Момент двигателя  {Kart.Engine.DriveTorque:0.0} Н·м", text);
            Label(36, 195, 250, $"Задняя ось Fx   {Kart.RearFx:+0;-0;0} Н", text);
            Label(36, 225, 250, $"Передняя ось Fy   {Kart.FrontFy:+0;-0;0} Н", text);
            Panel(w - 267, 20, 247, 215, Ink); Panel(w - 267, 20, 247, 3, Cyan);
            Label(w - 251, 33, 217, "ШИНЫ  /  v_lat, м/с", small);
            string[] names = { "ПЕРЕД Л", "ПЕРЕД П", "ЗАД Л", "ЗАД П" };
            for (int i = 0; i < 4; i++)
            {
                float y = 63 + i * 36;
                Label(w - 251, y, 215, $"{names[i]}    {Kart.Wheels[i].LateralSpeed:+0.00;-0.00;0.00}", text);
                Panel(w - 251, y + 27, 207, 3, new Color(0.16f, 0.23f, 0.28f));
                Panel(w - 251, y + 27, 207 * Kart.Wheels[i].GripUsage, 3, Kart.Handbrake && i >= 2 ? Pink : Cyan);
            }
            Label(w - 251, 207, 210, Kart.Handbrake ? "РУЧНИК: ЗАДНИЕ Cα = 0" : "СЦЕПЛЕНИЕ: ОБЫЧНОЕ", small);
            // RPM-график: текущая точка на той же AnimationCurve, которая используется физикой.
            Panel(20, 282, 285, 102, Ink);
            Label(36, 291, 250, $"Кривая момента  /  газ {Kart.Engine.ActualThrottle * 100:0}%", small);
            for (int i = 0; i < 65; i++)
            {
                float rpm = i / 64f * Kart.Config.MaxRpm;
                float torque = Mathf.Clamp01(Kart.Config.TorqueCurve.Evaluate(rpm) / 50f);
                Panel(37 + i * 3.85f, 367 - torque * 43, 3, 3, Cyan);
            }
            Panel(37 + Mathf.Clamp01(Kart.Engine.Rpm / Kart.Config.MaxRpm) * 247, 323, 2, 48, Pink);
            string status = Kart.Handbrake ? "ЗАНОС / РУЧНИК — ОТПУСТИ SPACE ДЛЯ ВОССТАНОВЛЕНИЯ СЦЕПЛЕНИЯ"
                : Kart.Engine.Rpm > Kart.Config.MaxRpm * 0.94f ? "КРАСНАЯ ЗОНА — ОГРАНИЧИТЕЛЬ УМЕНЬШАЕТ МОМЕНТ" : "ГАЗ, РУЛЬ И ТОРМОЗ — СИЛЫ ПРИЛОЖЕНЫ В ТОЧКАХ ШИН";
            if (!string.IsNullOrEmpty(Kart.DemoLabel)) status = Kart.DemoLabel + "  ·  " + status;
            Panel((w - 950) / 2, h - 101, 950, 81, Ink); Panel((w - 950) / 2, h - 101, 4, 81, Kart.Handbrake ? Pink : Cyan);
            Label((w - 950) / 2 + 16, h - 94, 920, status, Kart.Handbrake ? warning : text);
            Label((w - 950) / 2 + 16, h - 63, 920, "W/S газ/тормоз   A/D руль   Space ручник   R/C трек   T полигон   V камера   Tab настройки", small);
            Label((w - 950) / 2 + 16, h - 41, 920, $"μ {Kart.Config.Mu:0.00}   ·   Cα перед / зад {Kart.Config.FrontStiffness:0} / {Kart.Config.RearStiffness:0}   ·   J {Kart.Config.FlywheelInertia:0.00}", small);
            if (Settings) DrawSettings(w);
            GUI.matrix = old;
        }

        // Все параметры доступны в конфиге Inspector; здесь — наиболее полезные для сравнения на защите.
        private void DrawSettings(float width)
        {
            float x = width * 0.5f - 185;
            Panel(x, 115, 370, 376, Ink); Label(x + 18, 127, 330, "НАСТРОЙКА КАРТИНГА", title);
            Kart.Config.Mu = Slider(x, 172, "Сцепление μ", Kart.Config.Mu, 0.3f, 1.6f);
            Kart.Config.FrontStiffness = Slider(x, 226, "Cα передних шин", Kart.Config.FrontStiffness, 200, 1800);
            Kart.Config.RearStiffness = Slider(x, 280, "Cα задних шин", Kart.Config.RearStiffness, 200, 1800);
            Kart.Config.MaxSteerAngle = Slider(x, 334, "Угол руля", Kart.Config.MaxSteerAngle, 10, 35);
            Kart.Config.FlywheelInertia = Slider(x, 388, "Инерция маховика J", Kart.Config.FlywheelInertia, 0.08f, 0.8f);
            Label(x + 18, 450, 335, "Tab — закрыть · изменения только на этот запуск", small);
        }
        private float Slider(float x, float y, string name, float value, float min, float max)
        {
            Label(x + 18, y, 330, $"{name}: {value:0.00}", text);
            return GUI.HorizontalSlider(new Rect(x + 18, y + 30, 330, 15), value, min, max);
        }
    }
}
