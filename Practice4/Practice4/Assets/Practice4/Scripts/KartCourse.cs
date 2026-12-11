using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse.Practice4
{
    // Навигация дополнительного маршрута. Возврат на старт — явное действие игрока.
    public sealed class KartCourse : MonoBehaviour
    {
        public Vector3[] Route; // Центральная линия для мини-карты в мировых координатах.
        private KartController kart;
        private void Start() { kart = FindFirstObjectByType<KartController>(); }
        private void Update()
        {
            if (!kart || kart.ExternalControl || Keyboard.current == null) return;
            if (Keyboard.current.cKey.wasPressedThisFrame) kart.ResetPose(new Vector3(230, 0.215f, 0), Quaternion.identity, Vector3.zero);
            if (Keyboard.current.tKey.wasPressedThisFrame) kart.ResetPose(new Vector3(0, 0.215f, 0), Quaternion.identity, Vector3.zero);
        }
        // Координаты трека переводятся в компактную схему, точка показывает положение картинга.
        private Vector2 Map(Vector3 p) => new Vector2(48 + (p.x - 180) * 1.05f, 584 - (p.z + 24) * 0.55f);
        private void OnGUI()
        {
            if (!kart || Route == null) return;
            Matrix4x4 old = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            GUI.color = new Color(0.04f, 0.09f, 0.13f, 0.94f); GUI.DrawTexture(new Rect(20, 400, 205, 198), Texture2D.whiteTexture);
            GUI.color = Color.white; GUI.Label(new Rect(32, 406, 190, 24), "NEON PARK / МАРШРУТ");
            GUI.color = new Color(0.42f, 0.81f, 0.81f);
            for (int i = 0; i < Route.Length - 1; i++)
            {
                Vector2 a = Map(Route[i]), b = Map(Route[i + 1]), d = b - a;
                Matrix4x4 saved = GUI.matrix; GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
                GUI.DrawTexture(new Rect(a.x, a.y, d.magnitude + 1, 3), Texture2D.whiteTexture); GUI.matrix = saved;
            }
            if (kart.Body.position.x > 175 && kart.Body.position.x < 305 && kart.Body.position.z > -30 && kart.Body.position.z < 255)
            { Vector2 p = Map(kart.Body.position); GUI.color = new Color(1, 0.44f, 0.63f); GUI.DrawTexture(new Rect(p.x - 4, p.y - 3, 8, 8), Texture2D.whiteTexture); }
            GUI.color = Color.white; GUI.Label(new Rect(32, 575, 190, 22), "C — трек   /   T — полигон");
            GUI.matrix = old;
        }
    }
}
