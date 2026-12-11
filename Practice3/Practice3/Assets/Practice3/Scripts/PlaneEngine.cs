using UnityEngine;

namespace SimulationCourse.Practice3
{
    // Двигатель прикладывает только поступательную тягу вдоль носа, без управляющего момента.
    public sealed class PlaneEngine : MonoBehaviour
    {
        public Rigidbody Body;
        [Range(0, 1)] public float Throttle;
        public float MaximumThrust = 3600f;
        public float Response = 0.7f;
        public float FalloffSpeed = 100f;
        public bool ManualStep;
        public float ActualThrottle { get; private set; }
        public float Thrust { get; private set; }

        // Физическая тяга обновляется вместе с остальной физикой.
        private void FixedUpdate() { if (!ManualStep) Step(Time.fixedDeltaTime); }

        // Газ плавно догоняет положение рычага; доступная тяга падает с поступательной скоростью.
        public void Step(float dt)
        {
            ActualThrottle = Mathf.MoveTowards(ActualThrottle, Mathf.Clamp01(Throttle), Response * dt);
            float speed = Mathf.Max(0, Vector3.Dot(Body.linearVelocity, Body.rotation * Vector3.forward));
            Thrust = MaximumThrust * ActualThrottle * Mathf.Clamp01(1f - speed / FalloffSpeed);
            Body.AddForce(Body.rotation * Vector3.forward * Thrust, ForceMode.Force);
        }

        // Сбрасываем инерцию двигателя при перезапуске или подготовке испытания.
        public void ResetEngine(float throttle = 0) { Throttle = ActualThrottle = Mathf.Clamp01(throttle); Thrust = 0; }
    }
}
