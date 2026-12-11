using UnityEngine;

namespace SimulationCourse.Practice2
{
    // Размеры проёма и материалы одной рамки; решение о зачёте принимает GateCourse.
    public sealed class Gate : MonoBehaviour
    {
        public Vector2 Opening = new Vector2(5f, 4f);
        public float HalfDepth = 0.15f;
        public Renderer[] Bars;
        public Renderer[] Indicators;
        public Material Waiting, Active, Passed, Fault;

        // Меняем цвет перекладин и меток: 0 — ожидание, 1 — следующая, 2 — пройдена, 3 — ошибка.
        public void SetState(int state)
        {
            Material material = state == 3 ? Fault : state == 2 ? Passed : state == 1 ? Active : Waiting;
            foreach (Renderer bar in Bars) bar.sharedMaterial = material;
            foreach (Renderer indicator in Indicators) indicator.sharedMaterial = material;
        }
    }
}
