using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse.Practice3
{
    // Внешняя камера следует за курсом плавно; V переключает в место пилота.
    public sealed class PlaneCamera : MonoBehaviour
    {
        public Transform Follow;
        public bool Cockpit;
        private float heading;
        // Камеру обновляем после движения самолёта, сглаживая внешний ракурс по времени.
        private void LateUpdate()
        {
            if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame) Cockpit = !Cockpit;
            if (Cockpit)
            {
                transform.position = Follow.TransformPoint(new Vector3(0, 0.73f, 0.7f));
                transform.rotation = Follow.rotation;
                return;
            }
            Vector3 forward = Follow.forward;
            float goalHeading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            heading = Mathf.LerpAngle(heading, goalHeading, 1 - Mathf.Exp(-2f * Time.deltaTime));
            Quaternion orientation = Quaternion.Euler(0, heading, 0);
            Vector3 goal = Follow.position + orientation * new Vector3(12, 6, -17);
            float blend = Vector3.Distance(transform.position, goal) > 80 ? 1 : 1 - Mathf.Exp(-5 * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, goal, blend);
            transform.LookAt(Follow.position + Follow.forward * 3 + Vector3.up * 0.4f);
        }
    }
}
