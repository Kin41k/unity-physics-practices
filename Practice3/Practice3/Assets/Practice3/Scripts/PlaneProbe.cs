#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SimulationCourse.Practice3
{
    // Испытания выполняются в Play Mode с настоящими FixedUpdate, Rigidbody и коллизиями.
    public sealed class PlaneProbe : MonoBehaviour
    {
        private readonly List<string> results = new List<string>();
        private readonly List<string> csv = new List<string>();
        private readonly List<string> errors = new List<string>();
        private PlaneController plane;
        private PlaneTelemetry data;
        private float originalTimeScale;
        private float lastSample;
        private string phase;
        private Keyboard keyboard;

        private void Check(bool ok, string description) => results.Add((ok ? "PASS " : "FAIL ") + description);
        private void Log(string message, string trace, LogType type)
        { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); }

        // Записываем измерения в CSV, чтобы можно было разобрать неудачный сценарий по времени.
        private IEnumerator Fly(float seconds, Action command, Func<bool> completed = null)
        {
            float until = Time.fixedTime + seconds;
            while (Time.fixedTime < until)
            {
                if (completed != null && completed()) break;
                command();
                yield return new WaitForFixedUpdate();
                if (Time.fixedTime - lastSample > 0.049f)
                {
                    lastSample = Time.fixedTime;
                    Vector3 p = plane.Airframe.Body.position;
                    csv.Add(FormattableString.Invariant($"{phase},{Time.fixedTime:F3},{p.x:F3},{p.y:F3},{p.z:F3},{data.Speed:F3},{data.VerticalSpeed:F3},{data.Pitch:F3},{data.Bank:F3},{data.AngleOfAttack:F3},{plane.Stabilizer.AngleOfAttack:F3},{plane.Engine.Thrust:F1},{data.LoadFactor:F3},{data.Stalled}"));
                }
            }
        }

        // В тесте начальные условия задаются явно; дальше действует только физическая модель.
        private void Pose(Vector3 position, float speed, float pitch = 0)
        {
            plane.Airframe.ResetPose(position, Quaternion.Euler(-pitch, 0, 0), Vector3.forward * speed);
            plane.Engine.ResetEngine(); plane.SetCommands(0, 0, 0, 0); data.ResetMeasurement();
            Physics.SyncTransforms();
        }

        // Проверяем структуру, силы, ввод, взлёт, свободный полёт и управляемый выход из срыва.
        private IEnumerator Start()
        {
            Directory.CreateDirectory("Documentation");
            originalTimeScale = Time.timeScale; Time.timeScale = 4;
            Application.logMessageReceived += Log;
            plane = FindFirstObjectByType<PlaneController>(); data = FindFirstObjectByType<PlaneTelemetry>();
            plane.ExternalControl = true;
            csv.Add("phase,time,x,y,z,speed,vs,pitch,bank,aoa,tail_aoa,thrust,load_g,stalled");
            yield return null;
            var surfaces = plane.GetComponentsInChildren<AeroSurface>();
            Check(surfaces.Length == 4 && plane.GetComponentsInChildren<Rigidbody>().Length == 1, "Four AeroSurface and one Rigidbody");
            Check(plane.Airframe.Body.mass == 500 && plane.Airframe.Body.inertiaTensor.x > 0, "500 kg; explicit center of mass and inertia");
            Check(plane.Actions.FindActionMap("Plane") != null && plane.Actions.FindActionMap("Plane").actions.Count == 4, "Input Action Map Plane with four axes");
            plane.LeftWing.Coefficients(plane.LeftWing.ZeroLiftAngle + 15, out float peak, out float lowDrag);
            plane.LeftWing.Coefficients(plane.LeftWing.ZeroLiftAngle + 40, out float stalledCl, out float highDrag);
            Check(stalledCl < peak && highDrag > lowDrag, $"Stall curve: CL {peak:F3} -> {stalledCl:F3}; CD {lowDrag:F3} -> {highDrag:F3}");
            Pose(new Vector3(0, 120, 0), 30);
            phase = "forces";
            yield return Fly(0.1f, () => plane.SetCommands(0, 0, 0, 0));
            Check(Mathf.Abs(Vector3.Dot(plane.LeftWing.LiftForce.normalized, plane.LeftWing.PointVelocity.normalized)) < 0.001f, "Lift is perpendicular to point airflow");
            Check(Vector3.Dot(plane.LeftWing.DragForce, plane.LeftWing.PointVelocity) < 0, "Drag opposes point airflow");
            Rigidbody body = plane.Airframe.Body;
            body.angularVelocity = Vector3.right;
            Vector3 point = plane.Stabilizer.WorldPosition;
            Check(Vector3.Distance(body.GetPointVelocity(point), body.linearVelocity) > 3, "Point velocity includes angular motion of the tail");
            body.angularVelocity = Vector3.zero;

            keyboard = InputSystem.AddDevice<Keyboard>("Practice3 test keyboard");
            keyboard.MakeCurrent();
            plane.ExternalControl = false;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S, Key.D, Key.E, Key.LeftShift));
            yield return null; yield return null;
            Check(plane.Pitch > 0.9f && plane.Roll > 0.9f && plane.Yaw > 0.9f && plane.Engine.Throttle > 0, "Real Input System axes read S/D/E/Shift");
            float retained = plane.Engine.Throttle;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null; yield return null;
            Check(Mathf.Abs(plane.Engine.Throttle - retained) < 0.02f, "Throttle lever remains at selected setting");
            plane.ExternalControl = true; InputSystem.RemoveDevice(keyboard); keyboard = null;

            Pose(plane.Airframe.StartPosition, 0);
            phase = "takeoff";
            float maxLateral = 0, maxAltitude = 0;
            yield return Fly(34, () =>
            {
                float p = data.Speed > 25 && data.Altitude < 12 ? 0.18f : 0;
                plane.SetCommands(p, 0, 0, 1);
                maxLateral = Mathf.Max(maxLateral, Mathf.Abs(body.position.x));
                maxAltitude = Mathf.Max(maxAltitude, data.Altitude);
            });
            Check(maxAltitude > 12 && body.position.z > 80, $"Runway takeoff: height={maxAltitude:F2}m; speed={data.Speed:F2}m/s; z={body.position.z:F1}m");
            Check(maxLateral < 2, $"Straight ground run without yaw/roll input: lateral={maxLateral:F3}m");
            ScreenCapture.CaptureScreenshot("Documentation/Practice3-Takeoff.png");
            yield return null;

            Pose(new Vector3(0, 180, 0), 30);
            plane.Engine.ResetEngine(0.4f);
            phase = "neutral";
            float maxBank = 0, maxRate = 0;
            yield return Fly(20, () =>
            {
                plane.SetCommands(0, 0, 0, 0.4f);
                maxBank = Mathf.Max(maxBank, Mathf.Abs(data.Bank));
                maxRate = Mathf.Max(maxRate, body.angularVelocity.magnitude);
            });
            Check(maxBank < 5 && Mathf.Abs(data.Pitch) < 25 && data.Speed > 20,
                $"Controls released: bank={maxBank:F2}deg; pitch={data.Pitch:F2}deg; speed={data.Speed:F2}m/s; max angular rate={maxRate:F3}");
            Check(data.LoadFactor > 0.65f && data.LoadFactor < 1.4f, $"Cruise load factor={data.LoadFactor:F3}g");

            Pose(new Vector3(0, 180, 0), 30);
            phase = "roll";
            yield return Fly(0.35f, () => plane.SetCommands(0, 1, 0, 0.4f));
            Check(data.Bank > 3 && plane.LeftWing.LiftForce.magnitude > plane.RightWing.LiftForce.magnitude,
                $"Right roll from differential lift: bank={data.Bank:F2}deg");
            Pose(new Vector3(0, 180, 0), 30);
            phase = "yaw";
            yield return Fly(0.5f, () => plane.SetCommands(0, 0, 1, 0.4f));
            float yawRight = Vector3.Dot(body.rotation * Vector3.forward, Vector3.right);
            Check(yawRight > 0.02f, $"Right rudder turns nose right: heading={data.Heading:F2}deg");

            Pose(new Vector3(0, 260, 0), 30);
            plane.Engine.ResetEngine(0.1f);
            phase = "stall";
            bool sawStall = false;
            float minimumSpeed = 100, maxAoa = 0, minimumVs = 0;
            yield return Fly(12, () =>
            {
                plane.SetCommands(0.7f, 0, 0, 0.1f);
                sawStall |= data.Stalled;
                minimumSpeed = Mathf.Min(minimumSpeed, data.Speed);
                maxAoa = Mathf.Max(maxAoa, Mathf.Abs(plane.LeftWing.EffectiveAngle));
                minimumVs = Mathf.Min(minimumVs, data.VerticalSpeed);
            }, () => sawStall && data.VerticalSpeed < -2 && data.Speed < 18);
            Check(sawStall && minimumSpeed < 23 && minimumVs < -1,
                $"Real stall: seen={sawStall}; min speed={minimumSpeed:F2}; max effective AoA={maxAoa:F2}; min vertical={minimumVs:F2}");
            ScreenCapture.CaptureScreenshot("Documentation/Practice3-Stall.png");
            yield return null;
            phase = "recovery";
            // Как пилот: отдать штурвал до восстановления потока и скорости, затем плавно
            // вывести из снижения и уменьшить газ. Ввод меняет только рули и тягу.
            yield return Fly(12, () => plane.SetCommands(-0.3f, 0, 0, 1),
                () => !data.Stalled && data.Speed > 26 && data.Pitch < -5);
            yield return Fly(14, () =>
            {
                float pilotPitch = Mathf.Clamp((4 - data.Pitch) * 0.025f + body.angularVelocity.x * 0.18f, -0.3f, 0.25f);
                plane.SetCommands(pilotPitch, 0, 0, 0.45f);
            });
            Check(!data.Stalled && data.Speed > 23 && body.position.y > 15 && Mathf.Abs(data.Pitch) < 35,
                $"Recovery nose down + power: speed={data.Speed:F2}; effective AoA={plane.LeftWing.EffectiveAngle:F2}; pitch={data.Pitch:F2}; y={body.position.y:F2}");
            Check(data.VerticalSpeed > -3, $"Recovery arrests descent: vertical={data.VerticalSpeed:F2}m/s");
            ScreenCapture.CaptureScreenshot("Documentation/Practice3-Recovery.png");
            yield return null;
            Check(errors.Count == 0, "No runtime Console errors" + (errors.Count == 0 ? "" : ": " + string.Join("; ", errors)));
            File.WriteAllLines("Documentation/verification.txt", results);
            File.WriteAllLines("Documentation/flight-data.csv", csv);
            Debug.Log("Practice 3 verification:\n" + string.Join("\n", results));
            plane.Restart(); plane.ExternalControl = false;
            Destroy(gameObject);
        }

        // Восстанавливаем редактор после испытаний.
        private void OnDestroy()
        {
            Time.timeScale = originalTimeScale; Application.logMessageReceived -= Log;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (plane) plane.ExternalControl = false;
        }
    }
}
#endif
