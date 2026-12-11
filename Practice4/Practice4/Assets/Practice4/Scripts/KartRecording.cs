#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

namespace SimulationCourse.Practice4
{
    // Запись кадров Game View. Демонстрационный водитель подаёт только обычный ввод.
    public sealed class KartRecording : MonoBehaviour
    {
        private KartController kart;
        private int oldRate;
        private float oldScale;
        private string stage;
        private GUIStyle style;
        private IEnumerator Start()
        {
            Directory.CreateDirectory("Temp/KartRecording");
            oldRate = Time.captureFramerate; oldScale = Time.timeScale;
            Time.timeScale = 1; Time.captureFramerate = 30;
            kart = FindFirstObjectByType<KartController>(); kart.Restart(); kart.ExternalControl = true;
            var end = new WaitForEndOfFrame();
            for (int frame = 0; frame < 1110; frame++)
            {
                float t = frame / 30f;
                if (t < 2) { stage = "01 / KART LAB"; kart.SetInput(Vector2.zero, false); }
                else if (t < 20) { stage = "02 / РАЗГОН И ОГРАНИЧИТЕЛЬ"; kart.SetInput(Vector2.up, false); }
                else if (t < 21) { stage = "03 / ПОВОРОТ"; kart.SetInput(new Vector2(0.45f, 0), false); }
                else if (t < 22) { stage = "04 / ЗАНОС С РУЧНИКОМ"; kart.SetInput(new Vector2(0.65f, 0), true); }
                else if (t < 26) { stage = "05 / ТОРМОЖЕНИЕ"; kart.SetInput(Vector2.down, false); }
                else { stage = "06 / ОСТАНОВКА БЕЗ ЗАДНЕГО ХОДА"; kart.SetInput(Vector2.down, false); }
                kart.DemoLabel = "ДЕМО";
                yield return end;
                var texture = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes($"Temp/KartRecording/frame{frame:D5}.jpg", texture.EncodeToJPG(93)); Destroy(texture);
                if (frame % 90 == 0) File.WriteAllText("Temp/KartRecording/progress.txt", frame.ToString());
            }
            File.WriteAllText("Temp/KartRecording/done.txt", "1110 frames; 30 fps");
            kart.Restart(); Destroy(gameObject);
        }
        // Подпись текущего этапа не перекрывает приборы.
        private void OnGUI()
        {
            if (stage == null) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                style.normal.textColor = Color.white;
            }
            Matrix4x4 old = GUI.matrix; float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float x = Screen.width / scale / 2 - 235;
            Color oldColor = GUI.color;
            GUI.color = new Color(0.035f, 0.06f, 0.10f, 0.95f);
            GUI.DrawTexture(new Rect(x, 20, 470, 66), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.46f, 0.64f); GUI.DrawTexture(new Rect(x, 20, 470, 3), Texture2D.whiteTexture);
            GUI.color = oldColor;
            GUI.Label(new Rect(x, 32, 470, 40), stage, style); GUI.matrix = old;
        }
        private void OnDestroy()
        {
            Time.captureFramerate = oldRate; Time.timeScale = oldScale;
            if (kart) { kart.ExternalControl = false; kart.DemoLabel = ""; }
        }
    }
}
#endif
