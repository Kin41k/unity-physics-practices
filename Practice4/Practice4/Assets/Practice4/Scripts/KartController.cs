using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse.Practice4
{
    // Ввод и физический шаг всего картинга: сначала двигатель, затем силы четырёх шин.
    public sealed class KartController : MonoBehaviour
    {
        public KartConfig ConfigAsset;
        public KartConfig Config { get; private set; }
        public InputActionAsset Actions;
        public Rigidbody Body;
        public KartEngine Engine;
        public KartWheel[] Wheels;
        public float Steer { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public bool Handbrake { get; private set; }
        public bool ExternalControl; // Только для испытательного водителя и записи.
        public string DemoLabel;
        public float Speed => Body.linearVelocity.magnitude;
        public float RearFx => Wheels[2].Fx + Wheels[3].Fx;
        public float FrontFy => Wheels[0].Fy + Wheels[1].Fy;
        public float RearLateral => (Mathf.Abs(Wheels[2].LateralSpeed) + Mathf.Abs(Wheels[3].LateralSpeed)) * 0.5f;
        private InputAction move, handbrake;
        private Vector3 start;
        private Quaternion startRotation;
        private float targetSteer; // Заданный угол руля; фактический Steer меняется плавно.
        private float previousLoad; // Фактическая нагрузка ведущих шин с прошлого шага, Н·м.

        // Создаём runtime-копию настроек; вес и инерция задаются явно.
        private void Awake()
        {
            Config = Instantiate(ConfigAsset); Body = GetComponent<Rigidbody>(); Engine.Config = Config;
            Body.mass = Config.Mass; Body.centerOfMass = new Vector3(0, -0.10f, 0);
            Body.inertiaTensorRotation = Quaternion.identity; Body.inertiaTensor = new Vector3(65, 110, 75);
            Body.linearDamping = 0; Body.angularDamping = 0.04f;
            Body.interpolation = RigidbodyInterpolation.Interpolate; Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            start = Body.position; startRotation = Body.rotation;
            var map = Actions.FindActionMap("Kart", true);
            move = map.FindAction("Move", true); handbrake = map.FindAction("Handbrake", true); map.Enable();
            Engine.ResetEngine();
        }

        // Move.y < 0 — тормоз, задний ход моделью задания не предусмотрен.
        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Restart();
            if (ExternalControl) return;
            SetInput(move.ReadValue<Vector2>(), handbrake.IsPressed());
        }

        // Команды не меняют Transform: руление происходит от сил шин.
        public void SetInput(Vector2 input, bool handbrakeHeld)
        {
            targetSteer = Mathf.Clamp(input.x, -1, 1) * Config.MaxSteerAngle;
            Throttle = Mathf.Clamp01(input.y); Brake = Mathf.Clamp01(-input.y); Handbrake = handbrakeHeld;
        }

        // Двигатель вызывается один раз, его общий момент делится между задними колёсами.
        private void FixedUpdate()
        {
            Steer = Mathf.MoveTowards(Steer, targetSteer, 150 * Time.fixedDeltaTime);
            foreach (KartWheel wheel in Wheels) wheel.Sample(Body, Steer);
            float wheelSpeed = (Wheels[2].LongitudinalSpeed + Wheels[3].LongitudinalSpeed) * 0.5f / Config.WheelRadius;
            Engine.Step(Throttle, wheelSpeed, previousLoad, Time.fixedDeltaTime);
            float perWheelDrive = Engine.OutputTorque * Config.GearRatio / Config.WheelRadius * 0.5f;
            foreach (KartWheel wheel in Wheels)
                wheel.Apply(Body, Config, Steer, wheel.Front ? 0 : perWheelDrive, Brake, Handbrake, Time.fixedDeltaTime);
            previousLoad = (Wheels[2].AppliedDrive + Wheels[3].AppliedDrive) * Config.WheelRadius / Config.GearRatio;
            Vector3 v = Body.linearVelocity;
            Body.AddForce(-v * (0.5f * 1.225f * Config.DragArea * v.magnitude), ForceMode.Force);
        }

        // Только явный R или начало отдельного испытания задаёт исходную позу.
        public void ResetPose(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            Body.position = position; Body.rotation = rotation;
            Body.linearVelocity = velocity; Body.angularVelocity = Vector3.zero;
            targetSteer = Steer = previousLoad = 0; SetInput(Vector2.zero, false); Engine.ResetEngine();
            Physics.SyncTransforms(); Body.WakeUp();
        }
        public void Restart() { DemoLabel = ""; ResetPose(start, startRotation, Vector3.zero); }
        // Удаляем временную копию конфига и освобождаем карту ввода.
        private void OnDestroy() { move?.actionMap.Disable(); if (Config) Destroy(Config); }
    }
}
