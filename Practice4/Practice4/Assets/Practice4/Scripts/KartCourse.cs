using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse.Practice4
{
    // Быстрый возврат на трассу или учебный полигон по явной команде игрока.
    public sealed class KartCourse : MonoBehaviour
    {
        private KartController kart;
        private void Start() { kart = FindFirstObjectByType<KartController>(); }
        private void Update()
        {
            if (!kart || kart.ExternalControl || Keyboard.current == null) return;
            if (Keyboard.current.cKey.wasPressedThisFrame) kart.ResetPose(new Vector3(230, 0.215f, 0), Quaternion.identity, Vector3.zero);
            if (Keyboard.current.tKey.wasPressedThisFrame) kart.ResetPose(new Vector3(0, 0.215f, 0), Quaternion.identity, Vector3.zero);
        }
    }
}
