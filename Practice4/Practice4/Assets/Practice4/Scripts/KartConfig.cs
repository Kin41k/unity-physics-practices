using UnityEngine;

namespace SimulationCourse.Practice4
{
    // Все параметры модели в одном ассете. Во время игры контроллер делает копию,
    // поэтому ползунки не изменяют сохранённые значения проекта.
    [CreateAssetMenu(menuName = "Practice 4/Kart configuration")]
    public sealed class KartConfig : ScriptableObject
    {
        [Header("Шасси")]
        [Tooltip("Масса вместе с водителем, кг.")] public float Mass = 220;
        [Range(0.2f, 0.8f), Tooltip("Доля статического веса на передней оси.")] public float FrontWeight = 0.43f;
        [Tooltip("Коэффициент сцепления шины с трассой.")] public float Mu = 1.05f;
        [Tooltip("Боковая жёсткость одного переднего колеса, Н/(м/с).")] public float FrontStiffness = 950;
        [Tooltip("Боковая жёсткость одного заднего колеса, Н/(м/с).")] public float RearStiffness = 1200;
        [Tooltip("Доля нормальной силы, превращаемая в сопротивление качению.")] public float RollingResistance = 0.025f;
        [Tooltip("Максимальный угол передних колёс, градусы.")] public float MaxSteerAngle = 26;
        [Tooltip("Тормозная сила одного колеса до ограничения сцеплением, Н.")] public float BrakeForce = 1700;
        [Tooltip("Дополнительное сопротивление задних колёс при ручнике.")] public float HandbrakeRolling = 0.12f;
        [Tooltip("Радиус качения колеса, м.")] public float WheelRadius = 0.27f;
        [Header("Двигатель")]
        [Tooltip("X: об/мин, Y: момент в Н·м.")] public AnimationCurve TorqueCurve = new AnimationCurve(
            new Keyframe(0, 0), new Keyframe(1200, 28), new Keyframe(2300, 36),
            new Keyframe(3600, 43), new Keyframe(4500, 38), new Keyframe(5200, 0));
        [Tooltip("Момент инерции маховика, кг·м².")] public float FlywheelInertia = 0.16f;
        [Tooltip("Передаточное число от двигателя к ведущей оси.")] public float GearRatio = 7;
        [Tooltip("Обороты холостого хода.")] public float IdleRpm = 1200;
        [Tooltip("Красная зона: подача момента плавно отключается.")] public float MaxRpm = 5200;
        [Tooltip("Скорость изменения газа, 1/с.")] public float ThrottleResponse = 2.5f;
        [Tooltip("Коэффициент передачи момента сцеплением по разнице угловых скоростей.")] public float ClutchStiffness = 0.18f;
        [Tooltip("Эквивалентная лобовая площадь Cd·A, м².")] public float DragArea = 0.65f;
    }
}
