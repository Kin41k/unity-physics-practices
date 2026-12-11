using UnityEngine;

namespace SimulationCourse.Practice3
{
    // Винт, колёса и рули анимируются отдельно: визуал не добавляет Rigidbody и не управляет полётом.
    public sealed class PlaneVisual : MonoBehaviour
    {
        public PlaneController Controller;
        public Transform Propeller;
        public Transform[] Wheels;
        public Transform Elevator, Rudder, LeftAileron, RightAileron;
        // Скорость винта зависит от реального отклика двигателя; положения рулей отражают команды.
        private void Update()
        {
            float dt = Time.deltaTime;
            Propeller.Rotate(0, 0, Controller.Engine.ActualThrottle * 2600 * dt, Space.Self);
            float travel = Vector3.Dot(Controller.Airframe.Body.linearVelocity, transform.forward);
            foreach (Transform wheel in Wheels) wheel.Rotate(travel / 0.42f * Mathf.Rad2Deg * dt, 0, 0, Space.Self);
            Elevator.localRotation = Quaternion.Euler(-Controller.Stabilizer.Control * Controller.Stabilizer.MaxDeflection, 0, 0);
            Rudder.localRotation = Quaternion.Euler(-Controller.Yaw * Controller.Fin.MaxDeflection, 0, 0);
            LeftAileron.localRotation = Quaternion.Euler(-Controller.Roll * 14, 0, 0);
            RightAileron.localRotation = Quaternion.Euler(Controller.Roll * 14, 0, 0);
        }
    }
}
