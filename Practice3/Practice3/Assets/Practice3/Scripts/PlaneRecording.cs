#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

namespace SimulationCourse.Practice3
{
    // Воспроизводимая запись: тестовый пилот подаёт только команды рулей и газа, кадры берутся из Game.
    public sealed class PlaneRecording : MonoBehaviour
    {
        private PlaneController pilot;
        private PlaneTelemetry data;
        private int oldRate;
        private float oldScale;
        private bool oldBackground;
        private int stage;
        private float stageStart;
        private bool sawStall;
        private string heading, subtitle;
        private GUIStyle titleStyle, subtitleStyle;
        private const string Frames = "Temp/Practice3Recording";

        // Записываем последовательность: старт, взлёт, полёт без ввода, срыв, выход и вид из кабины.
        private IEnumerator Start()
        {
            Directory.CreateDirectory(Frames);
            oldRate = Time.captureFramerate; oldScale = Time.timeScale; oldBackground = Application.runInBackground;
            Time.timeScale = 1; Time.captureFramerate = 30; Application.runInBackground = true;
            pilot = FindFirstObjectByType<PlaneController>(); data = FindFirstObjectByType<PlaneTelemetry>();
            pilot.Restart(); pilot.ExternalControl = true;
            Change(0, "01  /  НА СТАРТЕ", "Демонстрация органов управления");
            var camera = FindFirstObjectByType<PlaneCamera>();
            camera.Cockpit = false;
            var end = new WaitForEndOfFrame();
            int frame;
            for (frame = 0; frame < 3600; frame++)
            {
                float t = Time.time - stageStart;
                switch (stage)
                {
                    case 0:
                        pilot.SetCommands(0, 0, 0, 0);
                        if (t > 2) Change(1, "02  /  ВЗЛЁТ", "Газ вверх · затем штурвал на себя");
                        break;
                    case 1:
                        pilot.SetCommands(data.Speed > 25 && data.Altitude < 12 ? 0.18f : 0, 0, 0, Mathf.Clamp01(t / 2.5f));
                        if (data.Altitude > 155) Change(2, "03  /  УСТОЙЧИВЫЙ ПОЛЁТ", "Рули отпущены · газ 40%");
                        break;
                    case 2:
                        pilot.SetCommands(0, 0, 0, 0.4f);
                        if (t > 22) Change(3, "04  /  СРЫВ", "Нос вверх · газ убран · скорость падает");
                        break;
                    case 3:
                        pilot.SetCommands(0.7f, 0, 0, 0.1f);
                        sawStall |= data.Stalled;
                        if (sawStall && data.VerticalSpeed < -2 && data.Speed < 18)
                            Change(4, "05  /  ВЫХОД ИЗ СРЫВА", "Штурвал от себя и полный газ");
                        break;
                    case 4:
                        pilot.SetCommands(-0.3f, 0, 0, 1);
                        if (!data.Stalled && data.Speed > 26 && data.Pitch < -5)
                            Change(5, "06  /  ВОССТАНОВЛЕНИЕ", "Плавный вывод из снижения");
                        break;
                    case 5:
                        float command = Mathf.Clamp((4 - data.Pitch) * 0.025f + pilot.Airframe.Body.angularVelocity.x * 0.18f, -0.3f, 0.25f);
                        pilot.SetCommands(command, 0, 0, 0.45f);
                        if (t > 14) { camera.Cockpit = true; Change(6, "07  /  ВИД ИЗ КАБИНЫ", "V · та же физическая модель"); }
                        break;
                    case 6:
                        pilot.SetCommands(0, 0, 0, 0.4f);
                        if (t > 3) { camera.Cockpit = false; Change(7, "08  /  ПОЛЁТ ПРОДОЛЖАЕТСЯ", "Тяга · четыре поверхности · один Rigidbody"); }
                        break;
                    case 7:
                        pilot.SetCommands(0, 0, 0, 0.4f);
                        break;
                }
                pilot.Demonstration = "ДЕМО";
                if (stage == 7 && Time.time - stageStart > 3) break;
                yield return end;
                Texture2D texture = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes($"{Frames}/frame{frame:D5}.jpg", texture.EncodeToJPG(93));
                Destroy(texture);
                if (frame % 90 == 0) File.WriteAllText(Frames + "/progress.txt", $"frame={frame}; stage={stage}; speed={data.Speed:F2}; height={data.Altitude:F2}");
            }
            File.WriteAllText(Frames + "/done.txt", $"frames={frame}; stage={stage}; sawStall={sawStall}; speed={data.Speed:F2}; vertical={data.VerticalSpeed:F2}");
            pilot.Restart(); Destroy(gameObject);
        }

        // Отмечаем начало этапа, чтобы подписи соответствовали происходящему в кадре.
        private void Change(int next, string title, string detail)
        { stage = next; stageStart = Time.time; heading = title; subtitle = detail; }

        // Подпись этапа находится между приборными панелями и не закрывает самолёт.
        private void OnGUI()
        {
            if (heading == null) return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                titleStyle.normal.textColor = new Color(1, 0.8f, 0.4f);
                subtitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
                subtitleStyle.normal.textColor = Color.white;
            }
            Matrix4x4 old = GUI.matrix; Color color = GUI.color;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float x = (Screen.width / scale - 490) * 0.5f;
            GUI.color = new Color(0.035f, 0.085f, 0.12f, 0.94f);
            GUI.DrawTexture(new Rect(x, 20, 490, 77), Texture2D.whiteTexture); GUI.color = color;
            GUI.Label(new Rect(x, 27, 490, 34), heading, titleStyle);
            GUI.Label(new Rect(x, 61, 490, 27), subtitle, subtitleStyle);
            GUI.matrix = old;
        }

        // После записи возвращаем обычный темп игры и управление пользователю.
        private void OnDestroy()
        {
            Time.captureFramerate = oldRate; Time.timeScale = oldScale; Application.runInBackground = oldBackground;
            if (pilot) { pilot.ExternalControl = false; pilot.Demonstration = ""; }
        }
    }
}
#endif
