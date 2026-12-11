using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse.Practice4
{
    // Визуальные колёса и камера следят за физическим корпусом, не создавая силы.
    public sealed class KartPresentation : MonoBehaviour
    {
        public KartController Kart;
        public Transform[] WheelSteering; // Поворотные узлы, передние — элементы 0 и 1.
        public Transform[] WheelRolling; // Геометрия шины внутри поворотного узла.
        public Transform FollowCamera;
        private bool overhead;
        private float yaw;

        // Колёса крутятся по скорости своей точки, передние повторяют фактический угол руля.
        private void Update()
        {
            for (int i = 0; i < 4; i++)
            {
                WheelSteering[i].localRotation = Quaternion.Euler(0, i < 2 ? Kart.Steer : 0, 0);
                WheelRolling[i].Rotate(Vector3.right, Kart.Wheels[i].LongitudinalSpeed / Kart.Config.WheelRadius * Mathf.Rad2Deg * Time.deltaTime, Space.Self);
            }
            if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame) overhead = !overhead;
        }

        // Внешний ракурс плавно следует за курсом; V удобен для наблюдения заноса сверху.
        private void LateUpdate()
        {
            Vector3 f = Kart.transform.forward;
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-4 * Time.deltaTime));
            Vector3 offset = overhead ? new Vector3(0, 15, -3) : new Vector3(3.2f, 3.0f, -5.7f);
            Vector3 goal = Kart.transform.position + Quaternion.Euler(0, yaw, 0) * offset;
            float blend = Vector3.Distance(FollowCamera.position, goal) > 25 ? 1 : 1 - Mathf.Exp(-8 * Time.deltaTime);
            FollowCamera.position = Vector3.Lerp(FollowCamera.position, goal, blend);
            FollowCamera.LookAt(Kart.transform.position + Kart.transform.forward * (overhead ? 1 : 2) + Vector3.up * 0.3f);
        }
    }
}
