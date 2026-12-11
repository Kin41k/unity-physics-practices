using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    public class RangeCamera : MonoBehaviour
    {
        public CannonController Cannon;
        private Vector3 _overviewPosition;
        private Quaternion _overviewRotation;
        private bool _aimView;
        private Camera _camera;
        private void Start()
        { _camera = GetComponent<Camera>(); _overviewPosition = transform.position; _overviewRotation = transform.rotation; }
        private void LateUpdate()
        {
            if (!Cannon) return;
            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) _aimView = !_aimView;
            _camera.orthographic = !_aimView;
            if (_aimView)
            {
                _camera.fieldOfView = 52;
                transform.position = Cannon.transform.TransformPoint(new Vector3(4, 5, -11));
                transform.LookAt(Cannon.Muzzle.position + Cannon.Muzzle.forward * 30);
            }
            else transform.SetPositionAndRotation(_overviewPosition, _overviewRotation);
        }
    }
}
