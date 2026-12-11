using UnityEngine;

namespace SimulationCourse.Practice4
{
    // Двигатель НЕ имеет FixedUpdate: шасси вызывает Step ровно один раз за физический шаг.
    public sealed class KartEngine : MonoBehaviour
    {
        public KartConfig Config;
        public float Rpm { get; private set; }
        public float DriveTorque { get; private set; } // Момент от сгорания после ограничителя.
        public float OutputTorque { get; private set; } // Момент, переданный сцеплением.
        public float ActualThrottle { get; private set; }
        public float LastLoadTorque { get; private set; }
        public int StepCount { get; private set; }
        private float omega; // Угловая скорость маховика, рад/с.
        private const float ToRpm = 60f / (2 * Mathf.PI);

        // Ставим маховик на холостой ход, обнуляем нагрузку прошлого шага.
        public void ResetEngine()
        {
            omega = Config.IdleRpm / ToRpm; Rpm = Config.IdleRpm;
            ActualThrottle = DriveTorque = OutputTorque = LastLoadTorque = 0; StepCount = 0;
        }

        // J·dω/dt = момент двигателя − внутреннее трение − фактическая нагрузка шин.
        public void Step(float throttle, float wheelAngularSpeed, float loadTorque, float dt)
        {
            StepCount++;
            ActualThrottle = Mathf.MoveTowards(ActualThrottle, Mathf.Clamp01(throttle), Config.ThrottleResponse * dt);
            float wheelOmega = Mathf.Abs(wheelAngularSpeed) * Config.GearRatio;
            omega = Mathf.Max(omega, wheelOmega, Config.IdleRpm / ToRpm);
            float limiter = Mathf.Clamp01((Config.MaxRpm - omega * ToRpm) / (Config.MaxRpm * 0.06f));
            DriveTorque = Mathf.Max(0, Config.TorqueCurve.Evaluate(omega * ToRpm)) * ActualThrottle * limiter;
            float friction = 2f + 0.008f * omega;
            LastLoadTorque = Mathf.Max(0, loadTorque);
            omega += (DriveTorque - friction - LastLoadTorque) / Mathf.Max(0.01f, Config.FlywheelInertia) * dt;
            // Ограничиваем обороты двигателя, но не скорость Rigidbody. При внешнем разгоне
            // колёса могут раскрутить мотор выше отсечки: ограничитель не является тормозом.
            omega = Mathf.Max(wheelOmega, Mathf.Clamp(omega, Config.IdleRpm / ToRpm, Config.MaxRpm / ToRpm));
            Rpm = omega * ToRpm;
            OutputTorque = Mathf.Min(50, Mathf.Max(0, omega - wheelOmega) * Config.ClutchStiffness) * ActualThrottle;
        }
    }
}
