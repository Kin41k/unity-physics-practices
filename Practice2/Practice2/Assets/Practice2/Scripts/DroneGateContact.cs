using UnityEngine;

namespace SimulationCourse.Practice2
{
    // Передаёт маршруту сведения о настоящих физических столкновениях с рамкой.
    public sealed class DroneGateContact : MonoBehaviour
    {
        public GateCourse Course;
        // Unity вызывает метод при начале столкновения; касание рамки делает заход нечистым.
        private void OnCollisionEnter(Collision collision)
        {
            var gate = collision.collider.GetComponentInParent<Gate>();
            if (gate) Course.NotifyContact(gate);
        }
    }
}
