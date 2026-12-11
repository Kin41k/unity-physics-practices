using UnityEngine;

namespace SimulationCourse.Practice2
{
    // Переводит команды пилота в наклон и вращение; выполняется перед автовыравниванием.
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DroneManualAttitude : MonoBehaviour
    {
        [SerializeField] private DroneAutoLevel autoLevel;
        [SerializeField] private float tiltDegrees = 23f;
        [SerializeField] private float yawRateDegrees = 100f;
        [SerializeField] private float manualTorque = 10f;
        public Vector3 Command { get; set; } // X — тангаж вперёд, Y — рыскание вправо, Z — крен вправо.
        public float TiltDegrees => tiltDegrees;
        private Rigidbody body;

        // Получаем физическое тело для приложения вращающих моментов.
        private void Awake() => body = GetComponent<Rigidbody>();

        // Со стабилизацией задаём желаемый наклон, без неё напрямую прикладываем момент от клавиш.
        private void FixedUpdate()
        {
            Vector2 tilt = Vector2.ClampMagnitude(new Vector2(Command.x, Command.z), 1);
            Vector3 up = body.rotation * Vector3.up;
            float yawRate = Command.y * yawRateDegrees * Mathf.Deg2Rad;
            if (autoLevel.Assisted)
            {
                // Горизонтальные оси учитывают курс дрона: W всегда наклоняет его вперёд по курсу.
                Vector3 forward = Vector3.ProjectOnPlane(body.rotation * Vector3.forward, Vector3.up);
                if (forward.sqrMagnitude < 0.001f)
                    forward = Vector3.Cross(body.rotation * Vector3.right, Vector3.up);
                Vector3 right = Vector3.Cross(Vector3.up, forward.normalized);
                autoLevel.DesiredUp = Quaternion.AngleAxis(tilt.x * tiltDegrees, right)
                    * Quaternion.AngleAxis(-tilt.y * tiltDegrees, forward.normalized) * Vector3.up;
            }
            else
            {
                // В свободном режиме отпускание клавиш не возвращает дрон к горизонту.
                body.AddRelativeTorque(new Vector3(tilt.x, 0, -tilt.y) * manualTorque, ForceMode.Acceleration);
            }

            // Отдельный регулятор приближает скорость рыскания к команде Q/E.
            float yawError = yawRate - Vector3.Dot(body.angularVelocity, up);
            body.AddTorque(up * yawError * 8f, ForceMode.Acceleration);
        }
    }
}
