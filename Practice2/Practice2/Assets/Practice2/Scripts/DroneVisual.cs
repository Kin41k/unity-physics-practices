using UnityEngine;

namespace SimulationCourse.Practice2
{
    // Внешний вид дрона: винты анимируются отдельно от физического тела.
    public sealed class DroneVisual : MonoBehaviour
    {
        public Transform[] Rotors;
        public DroneLift Lift;
        // Каждый кадр вращаем соседние винты в разные стороны; скорость зависит от газа.
        private void Update()
        {
            for (int i = 0; i < Rotors.Length; i++)
                Rotors[i].Rotate(0, ((i % 2) == 0 ? 1f : -1f) * (600f + 950f * Lift.Throttle) * Time.deltaTime, 0);
        }
    }
}
