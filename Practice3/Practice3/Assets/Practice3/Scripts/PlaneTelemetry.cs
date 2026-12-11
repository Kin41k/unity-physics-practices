using UnityEngine;

namespace SimulationCourse.Practice3
{
    // Собирает измерения физики для HUD: скорость, положение и удельную негравитационную силу.
    [DefaultExecutionOrder(30)]
    public sealed class PlaneTelemetry : MonoBehaviour
    {
        public PlaneAirframe Airframe;
        public PlaneController Controller;
        public float Speed => Airframe.Body.linearVelocity.magnitude;
        public float VerticalSpeed => Airframe.Body.linearVelocity.y;
        public float Altitude => Airframe.Body.position.y - Airframe.GroundHeight;
        public float AngleOfAttack => (Controller.LeftWing.AngleOfAttack + Controller.RightWing.AngleOfAttack) * 0.5f;
        public bool Stalled => Speed > 3 && (Controller.LeftWing.Stalled || Controller.RightWing.Stalled);
        public float LoadFactor { get; private set; } = 1;
        public float Pitch => Mathf.Asin(Mathf.Clamp((Airframe.Body.rotation * Vector3.forward).y, -1, 1)) * Mathf.Rad2Deg;
        public float Bank
        {
            get
            {
                Quaternion q = Airframe.Body.rotation;
                return Mathf.Atan2(-(q * Vector3.right).y, (q * Vector3.up).y) * Mathf.Rad2Deg;
            }
        }
        public float Heading
        {
            get { Vector3 f = Airframe.Body.rotation * Vector3.forward; return Mathf.Repeat(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 360); }
        }
        private Vector3 previousVelocity;
        private bool ready;

        // Перегрузка: из ускорения вычитаем гравитацию и проецируем результат на верх самолёта.
        private void FixedUpdate()
        {
            Vector3 velocity = Airframe.Body.linearVelocity;
            if (ready)
            {
                Vector3 specificForce = (velocity - previousVelocity) / Time.fixedDeltaTime - Physics.gravity;
                float measured = Vector3.Dot(specificForce, Airframe.Body.rotation * Vector3.up) / Physics.gravity.magnitude;
                LoadFactor = Mathf.Lerp(LoadFactor, measured, 1f - Mathf.Exp(-8 * Time.fixedDeltaTime));
            }
            previousVelocity = velocity; ready = true;
        }

        // При переносе в тесте забываем предыдущую скорость, чтобы не показать ложный скачок g.
        public void ResetMeasurement() { ready = false; LoadFactor = 1; }
    }
}
