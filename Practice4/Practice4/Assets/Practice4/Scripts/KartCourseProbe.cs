#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SimulationCourse.Practice4
{
    // Повторяемые заезды по новой геометрии, только в редакторе.
    public sealed class KartCourseProbe : MonoBehaviour
    {
        private readonly List<string> report = new List<string>();
        private KartController kart;
        private float originalScale;
        private void Check(bool ok, string description) => report.Add((ok ? "PASS " : "FAIL ") + description);

        private IEnumerator Start()
        {
            originalScale = Time.timeScale; Time.timeScale = 2;
            kart = FindFirstObjectByType<KartController>(); kart.ExternalControl = true;
            Check(GameObject.Find("Kenney racing tyre / paddock") == null, "Loose decorative wheels removed");
            Check(GameObject.Find("Slalom barrier 0").GetComponent<Collider>() != null, "Slalom obstacles have physical colliders");
            Check(GameObject.Find("Launch ramp").layer == 8 && GameObject.Find("Landing ramp").GetComponent<MeshCollider>() != null, "Ramps have drivable mesh colliders");
            yield return new WaitForSeconds(0.5f);
            ScreenCapture.CaptureScreenshot("Documentation/Practice4-Course.png"); yield return null;
            // Начальные условия задаются один раз; полёт и приземление определяет Rigidbody.
            kart.ResetPose(new Vector3(230, 0.215f, 88), Quaternion.identity, Vector3.forward * 14);
            float maxHeight = 0, airborne = 0, until = Time.fixedTime + 6;
            bool captured = false, airborneForceZero = true, touchedLanding = false;
            var data = new List<string> { "time,x,y,z,speed,up,grounded" };
            while (Time.fixedTime < until)
            {
                kart.SetInput(kart.Body.position.z > 134 ? Vector2.down : Vector2.up, false); yield return new WaitForFixedUpdate();
                maxHeight = Mathf.Max(maxHeight, kart.Body.position.y);
                int grounded = 0;
                foreach (var wheel in kart.Wheels)
                {
                    if (wheel.Grounded) grounded++;
                    else airborneForceZero &= Mathf.Abs(wheel.Fx) + Mathf.Abs(wheel.Fy) < 0.001f;
                }
                if (grounded == 0 && kart.Body.position.z > 106)
                {
                    airborne += Time.fixedDeltaTime;
                    if (!captured && airborne > 0.15f) { ScreenCapture.CaptureScreenshot("Documentation/Practice4-Jump.png"); captured = true; }
                }
                if (kart.Body.position.z > 111 && kart.Body.position.z < 129 && grounded > 0 && kart.Body.position.y > 0.3f) touchedLanding = true;
                Vector3 p = kart.Body.position;
                data.Add(System.FormattableString.Invariant($"{Time.fixedTime:F3},{p.x:F3},{p.y:F3},{p.z:F3},{kart.Speed:F3},{Vector3.Dot(kart.Body.rotation * Vector3.up, Vector3.up):F3},{grounded}"));
            }
            Check(maxHeight > 1.7f && airborne > 0.1f, $"Ramp creates actual jump: maximum body y={maxHeight:F2} m; airborne={airborne:F2} s");
            Check(airborneForceZero, "Airborne tyres apply no drive or lateral force");
            Check(touchedLanding, "Kart touches the elevated landing surface, without passing underneath");
            Check(kart.Body.position.z > 132 && kart.Body.position.y < 0.6f && Vector3.Dot(kart.Body.rotation * Vector3.up, Vector3.up) > 0.9f,
                $"Landing stays upright: position={kart.Body.position}; up={Vector3.Dot(kart.Body.rotation * Vector3.up, Vector3.up):F3}");
            File.WriteAllLines("Documentation/course-jump-data.csv", data);
            // Проверяем объезд слева и справа на той же физике: дорожные просветы шире картинга.
            foreach (float x in new[] { 225f, 235f })
            {
                float z = x < 230 ? 48 : 30;
                kart.ResetPose(new Vector3(x, 0.215f, z), Quaternion.identity, Vector3.forward * 6);
                until = Time.fixedTime + 2;
                while (Time.fixedTime < until) { kart.SetInput(Vector2.up, false); yield return new WaitForFixedUpdate(); }
                Check(kart.Body.position.z > z + 10, $"Slalom free lane at x={x}: passed obstacle");
            }
            // Фронтальный удар: блок не является декорацией без коллайдера.
            kart.ResetPose(new Vector3(226, 0.215f, 32), Quaternion.identity, Vector3.forward * 6);
            until = Time.fixedTime + 2;
            while (Time.fixedTime < until) { kart.SetInput(Vector2.zero, false); yield return new WaitForFixedUpdate(); }
            Check(kart.Body.position.z < 38, $"Slalom barrier stops chassis: z={kart.Body.position.z:F2}");
            // Короткое включение ручника перед первой шпилькой, затем восстановление сцепления.
            kart.ResetPose(new Vector3(230, 0.215f, 136), Quaternion.identity, Vector3.forward * 12);
            until = Time.fixedTime + 0.6f;
            float maxSlip = 0;
            while (Time.fixedTime < until)
            {
                kart.SetInput(new Vector2(0.55f, 0), true); yield return new WaitForFixedUpdate();
                maxSlip = Mathf.Max(maxSlip, kart.RearLateral);
            }
            Check(maxSlip > 1, $"Hairpin entry permits handbrake drift: rear slip={maxSlip:F2} m/s");
            ScreenCapture.CaptureScreenshot("Documentation/Practice4-Hairpin.png"); yield return null;
            until = Time.fixedTime + 0.8f;
            while (Time.fixedTime < until) { kart.SetInput(new Vector2(0.15f, 0), false); yield return new WaitForFixedUpdate(); }
            Check(Vector3.Dot(kart.Body.rotation * Vector3.up, Vector3.up) > 0.9f && kart.RearLateral < maxSlip,
                $"Hairpin drift stays upright and grip returns: rear slip={kart.RearLateral:F2} m/s");
            report.Insert(0, $"Unity {Application.unityVersion}; physical course verification");
            File.WriteAllLines("Documentation/course-verification.txt", report);
            Debug.Log("Course checks:\n" + string.Join("\n", report));
            kart.Restart(); kart.ExternalControl = false; Destroy(gameObject);
        }
        private void OnDestroy() { Time.timeScale = originalScale; if (kart) kart.ExternalControl = false; }

        // Отдельный рендер сцены для обзора планировки; временная камера не сохраняется в сцене.
        public static void Overview()
        {
            var o = new GameObject("Temporary overview camera"); var camera = o.AddComponent<Camera>();
            camera.transform.position = new Vector3(355, 260, -65); camera.transform.LookAt(new Vector3(238, 0, 114));
            camera.fieldOfView = 45; camera.farClipPlane = 900; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.74f, 0.84f, 0.87f);
            // Сдвигаем туман за границы кадра, сохраняя уже скомпилированный вариант шейдера.
            float fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance;
            RenderSettings.fogStartDistance = 1500; RenderSettings.fogEndDistance = 2000;
            var rt = new RenderTexture(1600, 1100, 24); camera.targetTexture = rt; camera.Render();
            RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
            var old = RenderTexture.active; RenderTexture.active = rt;
            var image = new Texture2D(1600, 1100, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1600, 1100), 0, 0); image.Apply();
            File.WriteAllBytes("Documentation/Practice4-TrackOverview.png", image.EncodeToPNG());
            RenderTexture.active = old; camera.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(image); Object.DestroyImmediate(o);
        }
    }
}
#endif
