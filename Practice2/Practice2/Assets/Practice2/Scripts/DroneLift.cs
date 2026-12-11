using UnityEngine;

namespace SimulationCourse.Practice2
{
    // Двигатель дрона: создаёт подъёмную силу вдоль его собственной оси вверх.
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DroneLift : MonoBehaviour
    {
        [Range(0, 1)] public float Throttle;
        [SerializeField] private float thrustAboveHover = 6f;
        [SerializeField] private float thrustBelowHover = 6f;
        private Rigidbody body;

        // Запоминаем Rigidbody, к которому будем прикладывать силу.
        private void Awake() => body = GetComponent<Rigidbody>();

        // На шаге физики переводим газ 0–100% в силу; при 50% она равна весу m·g.
        private void FixedUpdate()
        {
            float command = Mathf.Clamp01(Throttle) * 2f - 1f;
            float lift = -Physics.gravity.y + command * (command >= 0 ? thrustAboveHover : thrustBelowHover);
            // При наклоне часть тяги направлена вбок, поэтому для сохранения высоты нужен больший газ.
            body.AddForce((body.rotation * Vector3.up) * (body.mass * Mathf.Max(0f, lift)), ForceMode.Force);
        }
    }
}
