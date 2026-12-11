using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse.Practice3
{
    // Только ввод и раздача команд: управляющие моменты рождаются от аэродинамики поверхностей.
    [DefaultExecutionOrder(-50)]
    public sealed class PlaneController : MonoBehaviour
    {
        public InputActionAsset Actions;
        public PlaneAirframe Airframe;
        public PlaneEngine Engine;
        public AeroSurface LeftWing, RightWing, Stabilizer, Fin;
        public float ThrottleRate = 0.4f;
        public float ElevatorTrim = -0.035f;
        public float Pitch { get; private set; }
        public float Roll { get; private set; }
        public float Yaw { get; private set; }
        public bool ExternalControl;
        public string Demonstration { get; set; }
        private InputActionMap map;
        private InputAction pitch, roll, yaw, throttle;

        // Берём реальные действия из ассета .inputactions, карта называется Plane.
        private void Awake()
        {
            map = Actions.FindActionMap("Plane", true);
            pitch = map.FindAction("Pitch", true); roll = map.FindAction("Roll", true);
            yaw = map.FindAction("Yaw", true); throttle = map.FindAction("Throttle", true);
        }
        // Подписка карты включает все её привязки клавиатуры и геймпада.
        private void OnEnable() { if (map != null) map.Enable(); }
        private void OnDisable() { if (map != null) map.Disable(); }

        // Газ сохраняет положение рычага после отпускания Shift/Ctrl.
        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Restart();
            if (ExternalControl) return;
            SetCommands(pitch.ReadValue<float>(), roll.ReadValue<float>(), yaw.ReadValue<float>(),
                Mathf.Clamp01(Engine.Throttle + throttle.ReadValue<float>() * ThrottleRate * Time.deltaTime));
        }

        // Положительный Pitch = штурвал на себя: хвост получает меньшую подъёмную силу.
        public void SetCommands(float p, float r, float y, float gas)
        {
            Pitch = Mathf.Clamp(p, -1, 1); Roll = Mathf.Clamp(r, -1, 1); Yaw = Mathf.Clamp(y, -1, 1);
            Engine.Throttle = Mathf.Clamp01(gas);
            Stabilizer.Control = ElevatorTrim - Pitch;
            LeftWing.Control = Roll; RightWing.Control = -Roll;
            Fin.Control = -Yaw;
        }

        // Новый вылет начинается на полосе с убранным газом и нейтральными органами управления.
        public void Restart()
        {
            Demonstration = "";
            Airframe.ResetPose(Airframe.StartPosition, Airframe.StartRotation, Vector3.zero);
            Engine.ResetEngine(); SetCommands(0, 0, 0, 0);
        }
    }
}
