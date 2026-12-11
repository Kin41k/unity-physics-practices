#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SimulationCourse.Practice2
{
    // Служебная проверка в редакторе: имитирует клавиши и сохраняет результаты, в сборку не входит.
    public sealed class Practice2Probe : MonoBehaviour
    {
        private readonly List<string> results = new List<string>();
        private readonly List<string> errors = new List<string>();
        private Keyboard keyboard;
        private bool oldBackground;

        // Добавляем результат одной проверки в будущий текстовый отчёт.
        private void Check(bool ok, string text) => results.Add((ok ? "PASS " : "FAIL ") + text);
        // Собираем ошибки Console, чтобы в конце проверить отсутствие ошибок во время испытания.
        private void Log(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message);
        }

        // Отправляем состояние виртуальной клавиатуры в обычный Input System; пустой список отпускает клавиши.
        private void Keys(params Key[] keys)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }

        // Корутина последовательно проверяет полёт, стабилизацию, зачёт рамок и два полных заезда.
        private IEnumerator Start()
        {
            oldBackground = Application.runInBackground;
            Application.runInBackground = true;
            Application.logMessageReceived += Log;
            var pilot = FindFirstObjectByType<DronePilot>();
            var course = pilot.Course;
            var rb = pilot.Body;
            keyboard = InputSystem.AddDevice<Keyboard>("Practice2 verification keyboard");
            pilot.AutoLevel.Assisted = true;
            pilot.Restart();
            Keys();
            float initial = rb.position.y;
            yield return new WaitForSeconds(4);
            float drift = Mathf.Abs(rb.position.y - initial), tilt = Tilt(rb);
            Check(drift < 0.3f && tilt < 3, $"Hover 4 s: drift={drift:F4} m, tilt={tilt:F3}°");
            Check(FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length == 1 && course.Gates.Length == 6, "One Rigidbody and six gates");
            ScreenCapture.CaptureScreenshot("Documentation/Practice2-Start.png");

            Keys(Key.Space);
            yield return new WaitForSeconds(1);
            float rise = rb.position.y - initial;
            Check(rise > 1, $"Space 1 s: rise={rise:F3} m");
            Keys(); yield return null;
            pilot.Restart();
            Keys(Key.W); yield return new WaitForSeconds(1.25f);
            Check(rb.position.z > 0.5f, $"W 1.25 s: travel={rb.position.z:F3} m");
            Keys(); yield return null;
            pilot.Restart();
            Keys(Key.A); yield return new WaitForSeconds(0.6f);
            float bank = Tilt(rb);
            Keys(); yield return new WaitForSeconds(4);
            Check(bank > 5 && Tilt(rb) < 3, $"A 0.6 s: {bank:F3}°; after 4 s: {Tilt(rb):F3}°");

            pilot.Restart();
            Keys(Key.E); yield return new WaitForSeconds(0.5f);
            Check(Vector3.Angle(Vector3.forward, rb.rotation * Vector3.forward) > 12 && Tilt(rb) < 3, "E gives yaw without appreciable tilt");
            Keys(); yield return null;
            pilot.Restart();
            Keys(Key.T); yield return null; yield return null;
            Check(!pilot.AutoLevel.Assisted, "T disables stabilization");
            Keys(Key.A); yield return new WaitForSeconds(0.22f);
            Keys(); yield return new WaitForSeconds(0.6f);
            Check(Tilt(rb) > 8, $"Without auto-level: tilt persists at {Tilt(rb):F2}°");
            Keys(Key.T); yield return null; yield return null;
            Check(pilot.AutoLevel.Assisted, "T re-enables stabilization");
            Keys(); yield return null;
            pilot.Restart();

            // Отдельно проверяем правила судейства заданными отрезками движения.
            Gate first = course.Gates[0], second = course.Gates[1];
            Vector3 a = first.transform.position, b = second.transform.position;
            course.ResetRun(rb.position);
            course.Observe(b - Vector3.forward * 3f, 0);
            course.Observe(b + Vector3.forward * 3f, 1);
            Check(course.Passed == 0, "Skipping first gate does not count");
            course.ResetRun(a + Vector3.forward * 3);
            course.Observe(a + Vector3.forward * 3, 0);
            course.Observe(a - Vector3.forward * 3, 1);
            Check(course.Passed == 0, "Backward crossing does not count");
            course.Observe(a, 2);
            Check(course.Passed == 0, "Partial entry does not count");
            course.Observe(a + Vector3.forward * 3, 3);
            Check(course.Passed == 1, "Count only when hull has fully cleared");
            course.ResetRun(a - Vector3.forward * 3);
            Vector3 outside = a + Vector3.right * 2.3f;
            course.Observe(outside - Vector3.forward * 3, 0);
            course.Observe(outside + Vector3.forward * 3, 1);
            Check(course.Passed == 0 && course.Faults == 1, "Swept hull clipping frame is rejected");
            course.Observe(a - Vector3.forward * 3, 2);
            course.Observe(a + Vector3.forward * 3, 3);
            Check(course.Passed == 1, "Full retreat permits clean retry");

            pilot.Restart();
            // Затем проверяем настоящее физическое столкновение с перекладиной, а не только расчёт пути.
            rb.position = a + new Vector3(2.59f, 0, -3.5f);
            course.ResetRun(rb.position);
            rb.linearVelocity = Vector3.forward * 7f;
            yield return new WaitForSeconds(1.3f);
            Check(course.Passed == 0 && course.Contacts > 0, $"Real BoxCollider contact blocks score: {course.Contacts} contact(s)");
            pilot.Restart();

            Keys(Key.P); yield return null; yield return null;
            Keys();
            float deadline = Time.time + 32;
            var progression = new List<int>();
            int last = 0;
            while (!course.Finished && Time.time < deadline)
            {
                if (course.Passed != last) { last = course.Passed; progression.Add(last); }
                yield return null;
            }
            if (course.Passed != last) progression.Add(course.Passed);
            Check(string.Join(",", progression) == "1,2,3,4,5,6" && course.Contacts == 0 && course.Faults == 0,
                $"Physics-only demo: gates={string.Join(",", progression)}, contacts={course.Contacts}, faults={course.Faults}, time={course.Elapsed:F3}s");
            float final = course.Elapsed;
            yield return new WaitForSeconds(0.55f);
            Check(course.Finished && final > 0 && Mathf.Abs(final - course.Elapsed) < 0.001f, "Timer stops at the finish");
            ScreenCapture.CaptureScreenshot("Documentation/Practice2-Finish.png");
            Keys(Key.R); yield return null; yield return null;
            Keys(); yield return null;
            Check(course.Passed == 0 && course.Contacts == 0 && course.Elapsed == 0
                && !course.Demonstration && Vector3.Distance(rb.position, new Vector3(0, 3.15f, 0)) < 0.05f, "R resets run, timer and pose");

            // Проходим весь маршрут ручными командами: W и короткие нажатия Space/Ctrl, без режима демо.
            // По X = 0 есть место во всех проёмах, поэтому боковое управление здесь не требуется.
            float manualDeadline = Time.time + 55;
            int previousGas = -2;
            var manualProgression = new List<int>();
            last = 0;
            bool sideShot = false;
            while (!course.Finished && Time.time < manualDeadline)
            {
                if (course.Passed != last) { last = course.Passed; manualProgression.Add(last); }
                Gate gate = course.NextGate;
                float effort = (gate.transform.position.y - rb.position.y) * 2.6f - rb.linearVelocity.y * 3.1f;
                int gas = effort > 0.38f ? 1 : effort < -1.5f ? -1 : 0;
                if (!sideShot && course.Passed == 2)
                {
                    sideShot = true;
                    Keys(Key.W, Key.V); yield return null; yield return null;
                    previousGas = -2;
                    ScreenCapture.CaptureScreenshot("Documentation/Practice2-Course.png");
                }
                if (gas != previousGas)
                {
                    if (gas > 0) Keys(Key.W, Key.Space);
                    else if (gas < 0) Keys(Key.W, Key.LeftCtrl);
                    else Keys(Key.W);
                    previousGas = gas;
                }
                yield return null;
            }
            if (course.Passed != last) manualProgression.Add(course.Passed);
            Check(!course.Demonstration && string.Join(",", manualProgression) == "1,2,3,4,5,6"
                && course.Contacts == 0 && course.Faults == 0,
                $"Manual keyboard-only flight: gates={string.Join(",", manualProgression)}, contacts={course.Contacts}, faults={course.Faults}, time={course.Elapsed:F3}s, position={rb.position:F2}");
            Keys();
            Check(errors.Count == 0, "No runtime Console errors" + (errors.Count == 0 ? "" : ": " + string.Join("; ", errors)));
            results.Insert(0, $"Unity {Application.unityVersion}; dt={Time.fixedDeltaTime:F3}s");
            File.WriteAllLines("Documentation/verification.txt", results);
            Debug.Log("Practice 2 verification:\n" + string.Join("\n", results));
            Destroy(gameObject);
        }

        // Измеряем наклон между собственной осью вверх дрона и мировым вертикальным направлением.
        private static float Tilt(Rigidbody body) => Vector3.Angle(body.rotation * Vector3.up, Vector3.up);

        // После проверки удаляем виртуальную клавиатуру, снимаем подписку и восстанавливаем настройку фона.
        private void OnDestroy()
        {
            Application.logMessageReceived -= Log;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            Application.runInBackground = oldBackground;
        }
    }
}
#endif
