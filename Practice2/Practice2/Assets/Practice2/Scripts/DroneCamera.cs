using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse.Practice2
{
    // Камера сопровождения с двумя ракурсами, переключаемыми клавишей V.
    public sealed class DroneCamera : MonoBehaviour
    {
        public Transform Follow;
        private bool sideView;
        // После обновления дрона плавно перемещаем камеру и смотрим немного вперёд по трассе.
        private void LateUpdate()
        {
            if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame) sideView = !sideView;
            Vector3 offset = sideView ? new Vector3(11.5f, 7, -13) : new Vector3(0, 2.6f, -7.4f);
            Vector3 target = Follow.position + offset;
            float blend = (transform.position - target).sqrMagnitude > 225 ? 1 : 1 - Mathf.Exp(-7 * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, target, blend);
            transform.LookAt(Follow.position + new Vector3(0, 0.55f, sideView ? 8f : 9f));
        }
    }
}
