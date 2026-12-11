using UnityEngine;

namespace SimulationCourse
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class FlyingTarget : MonoBehaviour
    {
        public float Mass { get; private set; }
        public float Radius { get; private set; }
        public bool WasHit { get; private set; }
        private float _deathTime;
        public void Initialize(float mass, float radius, Vector3 velocity, float lifetime)
        {
            Mass = mass; Radius = radius;
            transform.localScale = Vector3.one * (2 * radius);
            GetComponent<SphereCollider>().radius = 0.5f;
            Rigidbody rb = GetComponent<Rigidbody>();
            rb.mass = mass; rb.useGravity = false; rb.linearDamping = 0;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = new Vector3(velocity.x, 0, velocity.z);
            _deathTime = Time.time + lifetime;
            name = $"Мишень · {mass:F2} kg · r={radius:F2} m";
        }

        private void Update()
        {
            if (Time.time >= _deathTime) Destroy(gameObject);
            Rigidbody rb = GetComponent<Rigidbody>();
            if (!WasHit && Mathf.Abs(rb.position.x) > 17 && Mathf.Sign(rb.linearVelocity.x) == Mathf.Sign(rb.position.x))
                rb.linearVelocity = new Vector3(-rb.linearVelocity.x, 0, 0);
        }
        private void OnCollisionEnter(Collision collision)
        {
            QuadraticDrag shot = collision.gameObject.GetComponent<QuadraticDrag>();
            if (WasHit || !shot || !shot.TryRegisterHit(this)) return;
            WasHit = true;
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
            {
                renderer.material.color = new Color(0.2f, 1f, 0.5f);
                renderer.material.SetTexture("_BaseMap", null);
            }
            _deathTime = Time.time + 0.65f;
        }
    }
}
