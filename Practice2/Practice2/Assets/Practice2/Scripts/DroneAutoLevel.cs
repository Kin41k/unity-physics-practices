using UnityEngine;

namespace SimulationCourse.Practice2
{
    // Автовыравнивание: поворачивает дрон к целевому наклону и гасит раскачивание.
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DroneAutoLevel : MonoBehaviour
    {
        public bool Assisted = true;
        public Vector3 DesiredUp { get; set; } = Vector3.up;
        [SerializeField] private float stiffness = 36f;
        [SerializeField] private float damping = 10f;
        private Rigidbody body;

        // При создании компонента запоминаем физическое тело дрона.
        private void Awake() => body = GetComponent<Rigidbody>();

        // На каждом шаге физики PD-регулятор исправляет наклон: ошибка задаёт момент, скорость его гасит.
        private void FixedUpdate()
        {
            if (!Assisted) return;
            Vector3 currentUp = body.rotation * Vector3.up;
            // Находим поворот между текущим и желаемым верхом без вычитания углов Эйлера.
            Quaternion error = Quaternion.FromToRotation(currentUp, DesiredUp);
            error.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            Vector3 restoring = Mathf.Abs(angle) < 0.001f ? Vector3.zero : axis * (angle * Mathf.Deg2Rad * stiffness);
            // Тормозим только изменение наклона, оставляя пилоту поворот вокруг собственной оси вверх.
            Vector3 tiltRate = Vector3.ProjectOnPlane(body.angularVelocity, currentUp);
            body.AddTorque(restoring - damping * tiltRate, ForceMode.Acceleration);
        }
    }
}
