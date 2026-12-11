#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SimulationCourse.Practice4
{
    // Редакторский демонстрационный водитель. Едет по настоящей трассе через SetInput.
    public sealed class KartRecording : MonoBehaviour
    {
        public bool CaptureFrames = true; // false — быстрый пробный заезд без кадров.
        private struct Point { public Vector3 Position; public float Speed; public string Stage; }
        private readonly List<Point> route = new List<Point>();
        private readonly List<string> telemetry = new List<string>();
        private KartController kart;
        private int oldRate, nearest, frame;
        private float oldScale, started, finished = -1, driftUntil, maximumSlip, airborne;
        private bool driftTriggered;
        private string stage;
        private GUIStyle style;

        // Слалом, рампа, две шпильки и разгон. Исходная поза задаётся только перед заездом.
        private void CreateRoute()
        {
            Add(230, 0, 6.2f, "01 / СТАРТ И СЛАЛОМ");
            Add(233.5f, 30, 6.2f, "01 / СТАРТ И СЛАЛОМ");
            Add(233.5f, 39, 6.2f, "01 / СТАРТ И СЛАЛОМ");
            Add(226.5f, 51, 6.2f, "01 / СТАРТ И СЛАЛОМ");
            Add(226.5f, 57, 6.2f, "01 / СТАРТ И СЛАЛОМ");
            Add(233.5f, 69, 6.2f, "01 / СТАРТ И СЛАЛОМ");
            Add(233.5f, 77, 12.5f, "02 / ТРАМПЛИН И ПРИЗЕМЛЕНИЕ");
            Add(230, 89, 12.5f, "02 / ТРАМПЛИН И ПРИЗЕМЛЕНИЕ");
            Add(230, 132, 12.5f, "02 / ТРАМПЛИН И ПРИЗЕМЛЕНИЕ");
            Add(230, 150, 8.5f, "03 / ШПИЛЬКА И РУЧНИК");
            Arc(244, 150, 14, 180, 0, 8.5f, "03 / ШПИЛЬКА И РУЧНИК");
            Add(258, 70, 11, "04 / ОБРАТНАЯ ПРЯМАЯ");
            Arc(272, 70, 14, 180, 360, 8.5f, "05 / ЛЕВАЯ ШПИЛЬКА");
            Add(286, 175, 16, "06 / РАЗГОН");
        }
        // Плотные точки нужны для плавного упреждения, Transform машины они не меняют.
        private void Add(float x, float z, float speed, string label)
        {
            Vector3 b = new Vector3(x, 0, z);
            if (route.Count == 0) { route.Add(new Point { Position = b, Speed = speed, Stage = label }); return; }
            Vector3 a = route[route.Count - 1].Position;
            int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b)));
            for (int i = 1; i <= n; i++) route.Add(new Point { Position = Vector3.Lerp(a, b, i / (float)n), Speed = speed, Stage = label });
        }
        private void Arc(float x, float z, float radius, float from, float to, float speed, string label)
        {
            for (int i = 1; i <= 45; i++)
            {
                float a = Mathf.Lerp(from, to, i / 45f) * Mathf.Deg2Rad;
                Add(x + radius * Mathf.Cos(a), z + radius * Mathf.Sin(a), speed, label);
            }
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory("Temp/KartRecording");
            if (File.Exists("Temp/KartRecording/done.txt")) File.Delete("Temp/KartRecording/done.txt");
            oldRate = Time.captureFramerate; oldScale = Time.timeScale;
            Time.timeScale = CaptureFrames ? 1 : 4; Time.captureFramerate = CaptureFrames ? 30 : 0;
            kart = FindFirstObjectByType<KartController>(); kart.Restart(); kart.ExternalControl = true;
            CreateRoute(); started = Time.time;
            telemetry.Add("time,point,x,y,z,speed,steer,handbrake,rear_slip");
            var end = new WaitForEndOfFrame();
            while (Time.time - started < 100 && (finished < 0 || Time.time - finished < 4))
            {
                kart.DemoLabel = "ДЕМО";
                yield return end;
                if (CaptureFrames)
                {
                    var texture = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes($"Temp/KartRecording/frame{frame:D5}.jpg", texture.EncodeToJPG(91)); Destroy(texture);
                }
                if (frame % 30 == 0)
                {
                    Vector3 p = kart.Body.position;
                    telemetry.Add(FormattableString.Invariant($"{Time.time-started:F2},{nearest},{p.x:F2},{p.y:F2},{p.z:F2},{kart.Speed:F2},{kart.Steer:F2},{kart.Handbrake},{kart.RearLateral:F2}"));
                    File.WriteAllText("Temp/KartRecording/progress.txt", $"frame={frame}; time={Time.time-started:F1}; point={nearest}/{route.Count}; {stage}");
                }
                frame++;
            }
            string summary = $"completed={finished >= 0}; frames={frame}; fps=30; point={nearest}/{route.Count}; maxRearSlip={maximumSlip:F2}; airborne={airborne:F2}";
            File.WriteAllLines("Temp/KartRecording/telemetry.csv", telemetry);
            File.WriteAllText("Temp/KartRecording/done.txt", summary);
            Debug.Log("Kart gameplay recording: " + summary);
            kart.Restart(); Destroy(gameObject);
        }

        // Упреждающая точка задаёт руль; газ и тормоз поддерживают скорость участка.
        private void FixedUpdate()
        {
            if (!kart || route.Count == 0) return;
            float t = Time.time - started;
            maximumSlip = Mathf.Max(maximumSlip, kart.RearLateral);
            bool grounded = false; foreach (var wheel in kart.Wheels) grounded |= wheel.Grounded;
            if (!grounded) airborne += Time.fixedDeltaTime;
            if (t < 2) { stage = "KART LAB / ГЕЙМПЛЕЙ"; kart.SetInput(Vector2.zero, false); return; }
            Vector3 position = kart.Body.position; position.y = 0;
            for (int i = nearest; i < Mathf.Min(nearest + 22, route.Count); i++)
                if ((route[i].Position - position).sqrMagnitude < (route[nearest].Position - position).sqrMagnitude) nearest = i;
            if (nearest >= route.Count - 4 || finished >= 0)
            {
                if (finished < 0) finished = Time.time;
                stage = "07 / ТОРМОЖЕНИЕ И ОСТАНОВКА"; kart.SetInput(Vector2.down, false); return;
            }
            stage = route[nearest].Stage;
            float look = Mathf.Clamp(2.4f + kart.Speed * 0.26f, 3.5f, 6);
            int target = nearest;
            while (target < route.Count - 1 && Vector3.Distance(position, route[target].Position) < look) target++;
            Vector3 velocity = kart.Body.linearVelocity; velocity.y = 0;
            Vector3 forward = velocity.magnitude > 2 ? velocity.normalized : kart.Body.rotation * Vector3.forward;
            Vector3 to = route[target].Position - position;
            float angle = Vector3.SignedAngle(forward, to, Vector3.up) * Mathf.Deg2Rad;
            float curvature = 2 * Mathf.Sin(angle) / Mathf.Max(to.magnitude, 1);
            float steer = (Mathf.Atan(1.07f * curvature) + 0.10f * kart.Speed * curvature) * Mathf.Rad2Deg / kart.Config.MaxSteerAngle;
            float speed = route[nearest].Speed;
            // Снижаем скорость заранее: поворот по-прежнему определяется силами шин.
            for (int i = nearest; i < Mathf.Min(nearest + 22, route.Count); i++)
                speed = Mathf.Min(speed, Mathf.Sqrt(route[i].Speed * route[i].Speed + 2 * 4 * Vector3.Distance(position, route[i].Position)));
            float pedal = Mathf.Clamp((speed - kart.Speed) * 0.8f, -1, 1);
            if (!driftTriggered && position.z > 147 && position.x < 233)
            { driftTriggered = true; driftUntil = Time.time + 0.65f; }
            bool handbrake = Time.time < driftUntil;
            if (handbrake) { steer = Mathf.Max(steer, 0.80f); pedal = 0; }
            kart.SetInput(new Vector2(Mathf.Clamp(steer, -1, 1), pedal), handbrake);
        }

        // Подпись этапа находится между обязательными приборами HUD.
        private void OnGUI()
        {
            if (stage == null) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                style.normal.textColor = Color.white;
            }
            Matrix4x4 old = GUI.matrix; float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float x = Screen.width / scale / 2 - 235; Color oldColor = GUI.color;
            GUI.color = new Color(0.035f, 0.06f, 0.10f, 0.95f); GUI.DrawTexture(new Rect(x, 20, 470, 58), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.46f, 0.64f); GUI.DrawTexture(new Rect(x, 20, 470, 3), Texture2D.whiteTexture);
            GUI.color = oldColor; GUI.Label(new Rect(x, 27, 470, 40), stage, style); GUI.matrix = old;
        }
        private void OnDestroy()
        {
            Time.captureFramerate = oldRate; Time.timeScale = oldScale;
            if (kart) { kart.ExternalControl = false; kart.DemoLabel = ""; }
        }
    }
}
#endif
