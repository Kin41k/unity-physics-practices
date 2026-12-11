using UnityEngine;

namespace SimulationCourse
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class QuadraticDrag : MonoBehaviour
    {
        [SerializeField] private float _mass = 4f;
        [SerializeField] private float _radius = 0.15f;
        public Vector3 Wind;
        public float AirDensity = 1.225f;
        public float DragCoefficient = 0.47f;
        public float Mass => _mass;
        public float Radius => _radius;
        public Rigidbody Body { get; private set; }
        public CannonController Owner { get; private set; }
        public bool HasHit { get; private set; }
        public bool Landed { get; private set; }
        public Vector3 LandingPosition { get; private set; }
        public Vector3 PredictedLanding;
        public float LandingError { get; private set; }

        private void Awake() { Body = GetComponent<Rigidbody>(); }

        public void SetPhysicalParams(float mass, float radius)
        {
            _mass = Mathf.Max(0.01f, mass);
            _radius = Mathf.Max(0.01f, radius);
            if (!Body) Body = GetComponent<Rigidbody>();
            Body.mass = _mass;
            Body.useGravity = false; // Gravity is included in the shared acceleration.
            Body.linearDamping = 0;
            Body.angularDamping = 0;
            Body.maxLinearVelocity = 200;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            transform.localScale = Vector3.one * (2f * _radius);
            GetComponent<SphereCollider>().radius = 0.5f;
        }

        public void Launch(CannonController owner, Vector3 velocity)
        {
            Owner = owner;
            Body.linearVelocity = velocity;
            Destroy(gameObject, 14f);
        }

        public void ApplyPhysicsStep()
        {
            if (!Landed)
                Body.AddForce(Ballistics.Acceleration(Body.linearVelocity, _mass, _radius,
                    Wind, AirDensity, DragCoefficient), ForceMode.Acceleration);
        }

        private void FixedUpdate() { ApplyPhysicsStep(); }

        public bool TryRegisterHit(FlyingTarget target)
        {
            if (HasHit || Landed || !Owner || !target || target.WasHit) return false;
            HasHit = true;
            Owner.RegisterHit();
            return true;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.gameObject.layer != 6 || Landed) return;
            Landed = true;
            LandingPosition = Body.position;
            LandingError = Vector3.Distance(new Vector3(Body.position.x, 0, Body.position.z),
                new Vector3(PredictedLanding.x, 0, PredictedLanding.z));
            if (Owner && !HasHit) Owner.ReportLanding(LandingError);
            Body.linearVelocity = Vector3.zero;
            Body.isKinematic = true;
            Destroy(gameObject, 2f);
        }
    }
}
