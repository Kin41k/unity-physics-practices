using UnityEngine;

namespace SimulationCourse
{
    public class RangeHUD : MonoBehaviour
    {
        public CannonController Cannon;
        public TargetSpawner Spawner;
        private GUIStyle _title, _label, _small, _number;
        private Texture2D _panel, _accent;
        private void Init()
        {
            _panel = Texture(new Color(0.035f, 0.075f, 0.11f, 0.95f));
            _accent = Texture(new Color(0.25f, 0.92f, 0.78f));
            _title = Style(26, Color.white, FontStyle.Bold);
            _number = Style(25, new Color(0.35f, 1, 0.82f), FontStyle.Bold);
            _label = Style(16, new Color(0.87f, 0.93f, 0.96f));
            _small = Style(13, new Color(0.58f, 0.72f, 0.79f));
        }
        private static Texture2D Texture(Color color)
        { var t = new Texture2D(1, 1); t.SetPixel(0, 0, color); t.Apply(); return t; }
        private static GUIStyle Style(int size, Color color, FontStyle weight = FontStyle.Normal)
        { return new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight,
            normal = { textColor = color }, wordWrap = true }; }

        private void OnGUI()
        {
            if (!Cannon || !Spawner) return;
            if (_panel == null) Init();
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            GUI.DrawTexture(new Rect(20, 20, 285, 670), _panel);
            GUI.DrawTexture(new Rect(20, 20, 285, 4), _accent);
            GUI.Label(new Rect(40, 37, 240, 25), "ПРАКТИКА 01 / ФИЗИКА", _small);
            GUI.Label(new Rect(40, 65, 250, 70), "Пушка\nи мишени", _title);
            GUI.Label(new Rect(40, 148, 245, 25), "СЛЕДУЮЩИЙ СНАРЯД", _small);
            GUI.Label(new Rect(40, 176, 245, 38), $"{Cannon.NextMass:F2} кг", _number);
            GUI.Label(new Rect(40, 216, 245, 28), $"Радиус  {Cannon.NextRadius:F3} м", _label);
            GUI.Label(new Rect(40, 246, 245, 28), $"Скорость  {Cannon.MuzzleSpeed:F0} м/с    ·    {Cannon.Elevation:F0}°", _label);
            GUI.Label(new Rect(40, 278, 245, 26), $"Полёт  {Cannon.Trajectory.FlightTime:F2} с", _label);
            Vector3 w = Cannon.Trajectory.Wind;
            GUI.Label(new Rect(40, 309, 245, 42), $"Ветер X/Z: {w.x:F1} / {w.z:F1} м/с\nρ = 1.225 кг/м³   ·   Cd = 0.47", _small);
            GUI.DrawTexture(new Rect(40, 362, 245, 1), _accent);
            GUI.Label(new Rect(40, 376, 245, 32), $"Выстрелы {Cannon.Shots}   /   Попадания {Cannon.Hits}", _label);
            GUI.Label(new Rect(40, 411, 245, 25), $"В воздухе: {Spawner.AliveCount} / {Spawner.MaxTargets} мишеней", _small);
            string last = Cannon.Shots > 0 ? $"Последнее ядро: {Cannon.LastMass:F2} кг / {Cannon.LastRadius:F3} м" : "Нажми Space для первого выстрела";
            GUI.Label(new Rect(40, 442, 245, 44), last, _small);
            GUI.Label(new Rect(40, 486, 245, 35), Cannon.LastLandingError >= 0
                ? $"Ошибка приземления: {Cannon.LastLandingError:F3} м" : "Ошибка появится после падения ядра", _small);
            GUI.DrawTexture(new Rect(40, 531, 245, 1), _accent);
            GUI.Label(new Rect(40, 544, 245, 142), "W A S D   движение\nQ / E       поворот\n↑ / ↓        угол ствола\nSPACE      выстрел\nF              вид от пушки\nR              сброс", _label);
            GUI.Label(new Rect(328, 24, 900, 26), "БАЛЛИСТИЧЕСКИЙ ПОЛИГОН     /     Сопротивление воздуха включено", _small);
            GUI.Label(new Rect(328, 662, 910, 36), "Бирюзовая линия — полёт следующего ядра до земли без столкновений с мишенями.\nМасса и радиус выбираются заново после каждого выстрела.", _small);
            foreach (FlyingTarget t in FindObjectsByType<FlyingTarget>(FindObjectsSortMode.None))
            {
                if (!Camera.main) break;
                Vector3 p = Camera.main.WorldToScreenPoint(t.transform.position + Vector3.up * (t.Radius + 0.45f));
                if (p.z > 0 && p.x / scale > 318)
                    GUI.Label(new Rect(p.x / scale - 62, (Screen.height - p.y) / scale - 20, 150, 30),
                        t.WasHit ? "ПОПАДАНИЕ!" : $"{t.Mass:F1} кг · {t.Radius:F2} м", _small);
            }
        }
    }
}
