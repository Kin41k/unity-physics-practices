using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse.Practice2
{
    // Связывает клавиатуру, двигатель, управление наклоном и состояние заезда.
    [DefaultExecutionOrder(-40)]
    public sealed class DronePilot : MonoBehaviour
    {
        public Rigidbody Body;
        public DroneLift Lift;
        public DroneManualAttitude Attitude;
        public DroneAutoLevel AutoLevel;
        public GateCourse Course;
        public bool Demo { get; private set; }
        private Vector3 start;
        private Quaternion startRotation;
        private Vector3 manual;
        private float throttle = 0.5f;

        // Сохраняем исходную позицию и ориентацию для перезапуска по R.
        private void Awake() { start = Body.position; startRotation = Body.rotation; }

        // Каждый кадр считываем клавиши: здесь ввод, а применение физических команд — в FixedUpdate.
        private void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.rKey.wasPressedThisFrame) Restart();
            if (k.tKey.wasPressedThisFrame) { Demo = false; AutoLevel.Assisted = !AutoLevel.Assisted; }
            if (k.pKey.wasPressedThisFrame)
            {
                if (Demo) Demo = false;
                else StartDemo();
            }
            manual = new Vector3(Axis(k.wKey.isPressed, k.sKey.isPressed),
                Axis(k.eKey.isPressed, k.qKey.isPressed), Axis(k.dKey.isPressed, k.aKey.isPressed));
            bool down = k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed || k.cKey.isPressed;
            throttle = Mathf.Clamp01(0.5f + 0.5f * Axis(k.spaceKey.isPressed, down));
        }

        // Из пары противоположных клавиш получаем -1, 0 или +1; две нажатые взаимно гасятся.
        private static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);

        // На каждом шаге физики передаём двигателю и управлению ручные команды либо команды демо.
        private void FixedUpdate()
        {
            if (Demo) FlyDemo();
            else
            {
                Attitude.Command = manual;
                Lift.Throttle = throttle;
            }
        }

        // Возвращаем дрон на старт, обнуляем скорости, счёт и таймер; выключаем демо.
        public void Restart()
        {
            Demo = false;
            Body.position = start;
            Body.rotation = startRotation;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Attitude.Command = Vector3.zero;
            AutoLevel.DesiredUp = Vector3.up;
            Lift.Throttle = 0.5f;
            Course.ResetRun(start);
        }

        // Начинаем автоматический показ трассы с включённой стабилизацией и пометкой «демо».
        public void StartDemo()
        {
            Restart();
            AutoLevel.Assisted = true;
            Course.MarkDemonstration();
            Demo = true;
        }

        // Убираем сохранённый ввод и возвращаем нейтральный газ 50%.
        public void ClearInput()
        {
            manual = Vector3.zero;
            throttle = 0.5f;
        }

        // При уходе из окна сбрасываем ввод, чтобы команда не осталась «зажатой».
        private void OnApplicationFocus(bool focused) { if (!focused) ClearInput(); }

        // Демо летит к следующей рамке через газ и наклон, используя ту же физику, что и пилот.
        private void FlyDemo()
        {
            Vector3 p = Body.position, v = Body.linearVelocity;
            Gate gate = Course.NextGate;
            Vector3 goal = gate ? gate.transform.position : Course.FinishPosition;
            float desiredSpeed = gate ? 4.6f : Mathf.Clamp((goal.z - p.z) * 0.7f, -2f, 4.6f);
            // Ошибка позиции/скорости задаёт ускорения для движения к центру проёма.
            float zAccel = (desiredSpeed - v.z) * 2.4f + v.z * Body.linearDamping;
            float xAccel = (goal.x - p.x) * 1.8f - v.x * 1.8f;
            float yAccel = (goal.y - p.y) * 2.8f - v.y * 2.2f;
            float gravity = -Physics.gravity.y;
            float tilt = Attitude.TiltDegrees * Mathf.Deg2Rad;
            Attitude.Command = new Vector3(Mathf.Clamp(Mathf.Atan2(zAccel, gravity) / tilt, -1, 1), 0,
                Mathf.Clamp(Mathf.Atan2(xAccel, gravity) / tilt, -1, 1));
            // При наклоне увеличиваем газ: вертикальная доля тяги уменьшается как cos угла.
            float verticalFactor = Mathf.Max(0.45f, Vector3.Dot(Body.rotation * Vector3.up, Vector3.up));
            Lift.Throttle = Mathf.Clamp01(0.5f + ((gravity + yAccel) / verticalFactor - gravity) / 12f);
        }
    }
}
