#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SimulationCourse.Practice4
{
    // Проверяет реальные сценарии в Play Mode. Не входит в Windows-сборку.
    public sealed class KartProbe : MonoBehaviour
    {
        private readonly List<string> results = new List<string>(), csv = new List<string>(), errors = new List<string>();
        private KartController kart;
        private float originalScale;
        private Keyboard keyboard;
        private string phase;
        private bool circleValid = true, rearZero = true, rpmValid = true, wheelCoupling = true;
        private float previousFixedTime = -1;
        private int previousSteps;
        private bool oncePerStep = true;

        private void Check(bool ok, string description) => results.Add((ok ? "PASS " : "FAIL ") + description);
        private void Log(string message, string trace, LogType type)
        { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); }

        // Каждый замер делается после обычного физического шага, силы не подменяются.
        private IEnumerator Drive(float seconds, Vector2 input, bool handbrake = false)
        {
            float until = Time.fixedTime + seconds, sampleTime = -1;
            while (Time.fixedTime < until)
            {
                kart.SetInput(input, handbrake);
                yield return new WaitForFixedUpdate();
                foreach (var wheel in kart.Wheels)
                {
                    circleValid &= new Vector2(wheel.Fx, wheel.Fy).magnitude <= kart.Config.Mu * wheel.NormalLoad + 0.05f;
                    if (handbrake && !wheel.Front) rearZero &= Mathf.Abs(wheel.Fy) < 0.001f;
                }
                rpmValid &= kart.Engine.Rpm <= kart.Config.MaxRpm + 1;
                float wheelRpm = Mathf.Abs((kart.Wheels[2].LongitudinalSpeed + kart.Wheels[3].LongitudinalSpeed) / 2)
                    / kart.Config.WheelRadius * kart.Config.GearRatio * 60 / (2 * Mathf.PI);
                wheelCoupling &= kart.Engine.Rpm + 0.1f >= wheelRpm;
                if (previousFixedTime >= 0 && Time.fixedTime > previousFixedTime)
                    oncePerStep &= kart.Engine.StepCount - previousSteps == Mathf.RoundToInt((Time.fixedTime - previousFixedTime) / Time.fixedDeltaTime);
                previousFixedTime = Time.fixedTime; previousSteps = kart.Engine.StepCount;
                if (Time.fixedTime - sampleTime > 0.09f)
                {
                    sampleTime = Time.fixedTime; Vector3 p = kart.Body.position;
                    csv.Add(FormattableString.Invariant($"{phase},{Time.fixedTime:F3},{p.x:F3},{p.z:F3},{kart.Speed:F3},{kart.Engine.Rpm:F1},{kart.Engine.DriveTorque:F3},{kart.RearFx:F2},{kart.FrontFy:F2},{kart.RearLateral:F3},{kart.Steer:F2},{kart.Handbrake}"));
                }
            }
        }

        // Явные начальные условия отдельного теста. Во время заезда положение меняется только физикой.
        private void Pose(float speed = 0)
        {
            kart.ResetPose(new Vector3(0, 0.215f, 0), Quaternion.identity, Vector3.forward * speed);
            previousFixedTime = -1;
        }

        private IEnumerator Start()
        {
            originalScale = Time.timeScale; Time.timeScale = 4;
            Application.logMessageReceived += Log;
            kart = FindFirstObjectByType<KartController>(); kart.ExternalControl = true;
            csv.Add("phase,time,x,z,speed,rpm,torque,rear_fx,front_fy,rear_lateral,steer,handbrake");
            yield return new WaitForSeconds(1);
            ScreenCapture.CaptureScreenshot("Documentation/Practice4-Start.png"); yield return null;
            var hud = FindFirstObjectByType<KartHud>(); hud.Settings = true;
            yield return null;
            ScreenCapture.CaptureScreenshot("Documentation/Practice4-Settings.png"); yield return null;
            hud.Settings = false;
            Check(kart.GetComponentsInChildren<Rigidbody>().Length == 1 && kart.Wheels.Length == 4, "One Rigidbody and four tyre points");
            Check(kart.Body.centerOfMass.y < 0 && kart.Body.GetComponent<Collider>().sharedMaterial.dynamicFriction == 0, "Low center of mass and frictionless chassis");
            keyboard = InputSystem.AddDevice<Keyboard>("Kart verification keyboard"); keyboard.MakeCurrent();
            kart.ExternalControl = false; InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D, Key.Space));
            yield return null; yield return null;
            Check(kart.Throttle > 0.5f && kart.Handbrake, "Input System Move + Handbrake read keyboard");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null;
            kart.ExternalControl = true; InputSystem.RemoveDevice(keyboard); keyboard = null;
            Pose(); phase = "acceleration";
            yield return Drive(12, Vector2.up);
            Check(kart.Speed > 12 && kart.Speed < 25 && kart.Engine.Rpm > 4000,
                $"12 s acceleration: speed={kart.Speed:F3}m/s, RPM={kart.Engine.Rpm:F1}");
            float speed12 = kart.Speed;
            ScreenCapture.CaptureScreenshot("Documentation/Practice4-Speed.png"); yield return null;
            yield return Drive(12, Vector2.up);
            Check(kart.Speed < 25 && Mathf.Abs(kart.Speed - speed12) < 3, $"Speed approaches limiter: 12s={speed12:F3}, 24s={kart.Speed:F3}");
            phase = "braking"; yield return Drive(4, Vector2.down);
            Check(kart.Speed < 1, $"Full brake stops in 4 s: speed={kart.Speed:F4}");
            yield return Drive(3, Vector2.down);
            Check(Vector3.Dot(kart.Body.linearVelocity, kart.Body.rotation * Vector3.forward) > -0.02f && kart.Speed < 0.1f,
                $"Brake does not reverse: speed={kart.Speed:F5}");
            Pose(15); phase = "steering"; yield return Drive(1.5f, new Vector2(1, 0));
            float turn = Vector3.Angle(Vector3.forward, kart.Body.rotation * Vector3.forward);
            float normalPathTurn = Vector3.Angle(Vector3.forward, kart.Body.linearVelocity);
            Check(turn > 15, $"Steering changes heading in 1.5 s: {turn:F2}deg");
            Check(Vector3.Dot(kart.Body.rotation * Vector3.up, Vector3.up) > 0.95f, "Kart does not roll over");
            float oldMu = kart.Config.Mu; kart.Config.Mu = 0.4f;
            Pose(15); phase = "low-grip"; yield return Drive(1.5f, new Vector2(1, 0));
            float lowGripPathTurn = Vector3.Angle(Vector3.forward, kart.Body.linearVelocity);
            Check(lowGripPathTurn < normalPathTurn, $"Lower mu gives wider path: normal={normalPathTurn:F2}deg; low grip={lowGripPathTurn:F2}deg");
            kart.Config.Mu = oldMu;
            Pose(); phase = "inertia-normal"; yield return Drive(5, Vector2.up); float normalAcceleration = kart.Speed;
            float oldJ = kart.Config.FlywheelInertia; kart.Config.FlywheelInertia *= 5;
            Pose(); phase = "inertia-heavy"; yield return Drive(5, Vector2.up); float heavyAcceleration = kart.Speed;
            Check(heavyAcceleration < normalAcceleration - 0.1f, $"Heavier flywheel slows acceleration: normal={normalAcceleration:F3}; 5J={heavyAcceleration:F3}m/s");
            kart.Config.FlywheelInertia = oldJ;
            Pose(16); phase = "turn-normal"; yield return Drive(1.2f, new Vector2(0.65f, 0));
            float normalSlip = kart.RearLateral;
            Pose(16); phase = "turn-handbrake"; yield return Drive(1.2f, new Vector2(0.65f, 0), true);
            float handbrakeSlip = kart.RearLateral;
            Check(handbrakeSlip > normalSlip + 1.5f, $"Handbrake increases rear lateral speed: normal={normalSlip:F3}, handbrake={handbrakeSlip:F3}");
            ScreenCapture.CaptureScreenshot("Documentation/Practice4-Drift.png"); yield return null;
            phase = "grip-restored"; yield return Drive(3, Vector2.zero);
            Check(kart.RearLateral < handbrakeSlip, $"Releasing handbrake restores lateral grip: slip={kart.RearLateral:F3}m/s");
            Check(circleValid, "Every tyre force remains inside friction circle");
            Check(rearZero, "Rear Fy is zero while handbrake is held");
            Check(rpmValid, "RPM remains at or below MaxRpm under power on flat ground");
            Check(wheelCoupling, "Engine RPM is not below wheel RPM multiplied by gear ratio");
            Check(oncePerStep, "Engine is called exactly once per fixed step");
            float totalN = 0; foreach (var wheel in kart.Wheels) totalN += wheel.NormalLoad;
            Check(Mathf.Abs(totalN - kart.Config.Mass * Physics.gravity.magnitude) < 0.1f, "Static wheel loads sum to mg");
            Check(errors.Count == 0, "No runtime Console errors" + (errors.Count == 0 ? "" : ": " + string.Join("; ", errors)));
            results.Insert(0, $"Unity {Application.unityVersion}; fixed step={Time.fixedDeltaTime:F3}s");
            File.WriteAllLines("Documentation/verification.txt", results); File.WriteAllLines("Documentation/driving-data.csv", csv);
            Debug.Log("Practice 4 verification:\n" + string.Join("\n", results));
            kart.Restart(); kart.ExternalControl = false; Destroy(gameObject);
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= Log; Time.timeScale = originalScale;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (kart) kart.ExternalControl = false;
        }
    }
}
#endif
