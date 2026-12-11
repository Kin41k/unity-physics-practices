using UnityEngine;

namespace SimulationCourse.Practice4
{
    // Точка контакта шины. Колесо не поддерживает вес: это делает коллайдер корпуса.
    public sealed class KartWheel : MonoBehaviour
    {
        public bool Front; // Передняя ось поворачивается и сохраняет боковое сцепление при ручнике.
        public Vector3 LocalPoint; // Точка контакта в координатах корпуса, м.
        public float LongitudinalSpeed { get; private set; } // v_long вдоль повернутой шины, м/с.
        public float LateralSpeed { get; private set; } // v_lat поперёк шины, м/с.
        public float NormalLoad { get; private set; } // Статическая нагрузка этого колеса, Н.
        public float Fx { get; private set; } // Продольная сила после фрикционного круга, Н.
        public float Fy { get; private set; } // Боковая сила после фрикционного круга, Н.
        public float GripUsage { get; private set; } // Доля использованного сцепления 0..1.
        public float AppliedDrive { get; private set; } // Доля тяги, действительно переданная земле, Н.
        public bool Grounded { get; private set; } // Под точкой есть трасса, иначе силы равны нулю.

        // Берём скорость именно точки Rigidbody: поворот корпуса меняет скорость каждого колеса.
        public void Sample(Rigidbody body, float steer)
        {
            Vector3 position = body.position + body.rotation * LocalPoint;
            Quaternion direction = body.rotation * Quaternion.Euler(0, Front ? steer : 0, 0);
            Vector3 velocity = body.GetPointVelocity(position);
            LongitudinalSpeed = Vector3.Dot(velocity, direction * Vector3.forward);
            LateralSpeed = Vector3.Dot(velocity, direction * Vector3.right);
            Grounded = Physics.Raycast(position + Vector3.up * 0.16f, Vector3.down, 0.38f, 1 << 8, QueryTriggerInteraction.Ignore);
        }

        // Вычисляем Fx/Fy и вместе ограничиваем их кругом μN, затем прикладываем в точке контакта.
        public void Apply(Rigidbody body, KartConfig c, float steer, float drive, float brake, bool handbrake, float dt)
        {
            NormalLoad = c.Mass * Physics.gravity.magnitude * (Front ? c.FrontWeight : 1 - c.FrontWeight) * 0.5f;
            float lateralStiffness = Front ? c.FrontStiffness : handbrake ? 0 : c.RearStiffness;
            float rolling = c.RollingResistance + (!Front && handbrake ? c.HandbrakeRolling : 0);
            float resistance = -(rolling * NormalLoad + brake * c.BrakeForce) * (float)System.Math.Tanh(LongitudinalSpeed / 0.45f);
            // Около нуля сопротивление не должно за один шаг разогнать тело в обратную сторону.
            float stopBound = Mathf.Abs(LongitudinalSpeed) * c.Mass * 0.25f / dt;
            resistance = Mathf.Clamp(resistance, -stopBound, stopBound);
            Vector2 force = new Vector2(drive + resistance, -lateralStiffness * LateralSpeed);
            float limit = c.Mu * NormalLoad;
            Vector2 limited = Vector2.ClampMagnitude(force, limit);
            GripUsage = limit > 0 ? limited.magnitude / limit : 0;
            float scale = force.magnitude > 0.0001f ? limited.magnitude / force.magnitude : 0;
            AppliedDrive = Grounded ? drive * scale : 0;
            Fx = Grounded ? limited.x : 0; Fy = Grounded ? limited.y : 0;
            Quaternion direction = body.rotation * Quaternion.Euler(0, Front ? steer : 0, 0);
            Vector3 position = body.position + body.rotation * LocalPoint;
            body.AddForceAtPosition(direction * new Vector3(Fy, 0, Fx), position, ForceMode.Force);
        }
    }
}
