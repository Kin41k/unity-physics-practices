using UnityEngine;

namespace SimulationCourse
{
    // Shared by the preview and the Rigidbody: quadratic drag relative to moving air.
    public static class Ballistics
    {
        public static Vector3 Acceleration(Vector3 velocity, float mass, float radius,
            Vector3 wind, float density, float coefficient)
        {
            Vector3 relative = velocity - wind;
            float area = Mathf.PI * radius * radius;
            return Physics.gravity - 0.5f * density * coefficient * area / Mathf.Max(mass, 0.01f)
                * relative.magnitude * relative;
        }

        public static void Step(ref Vector3 position, ref Vector3 velocity, float mass,
            float radius, Vector3 wind, float density, float coefficient, float dt)
        {
            velocity += Acceleration(velocity, mass, radius, wind, density, coefficient) * dt;
            position += velocity * dt;
        }
    }
}
