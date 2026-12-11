using UnityEngine;

namespace SimulationCourse.Practice3
{
    // Явные масса, центр масс и инерция. Здесь же лобовое сопротивление фюзеляжа.
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PlaneAirframe : MonoBehaviour
    {
        public Rigidbody Body;
        public bool ManualStep;
        public float GroundHeight = 1.15f;
        public Vector3 StartPosition { get; private set; }
        public Quaternion StartRotation { get; private set; }
        public int GroundContacts { get; private set; }

        // Задаём физические параметры в коде, независимо от автоматического расчёта коллайдеров.
        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = 500f; Body.linearDamping = 0.025f; Body.angularDamping = 0.08f;
            Body.centerOfMass = new Vector3(0, -0.05f, 0);
            Body.inertiaTensorRotation = Quaternion.identity;
            Body.inertiaTensor = new Vector3(1800, 2800, 2300);
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            StartPosition = Body.position; StartRotation = Body.rotation;
        }

        // Фюзеляж не создаёт управляющий момент: только сопротивление в центре масс.
        private void FixedUpdate() { if (!ManualStep) Step(); }
        public void Step()
        {
            Vector3 v = Body.linearVelocity;
            Body.AddForce(-v * (0.5f * 1.225f * 0.48f * v.magnitude), ForceMode.Force);
        }

        // Перенос разрешён только для явного перезапуска, не для управления полётом.
        public void ResetPose(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            Body.position = position; Body.rotation = rotation;
            Body.linearVelocity = velocity; Body.angularVelocity = Vector3.zero;
            GroundContacts = 0; Body.WakeUp();
        }

        // Контакты с землёй нужны для отображения состояния, но не подменяют аэродинамику.
        private void OnCollisionEnter(Collision c) { if (c.collider.gameObject.layer == 8) GroundContacts++; }
        private void OnCollisionExit(Collision c) { if (c.collider.gameObject.layer == 8) GroundContacts = Mathf.Max(0, GroundContacts - 1); }
    }
}
