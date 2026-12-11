using UnityEngine;

namespace SimulationCourse.Practice3
{
    // Одна поверхность: силы из скорости её точки, а вращение самолёта возникает от плеча силы.
    public sealed class AeroSurface : MonoBehaviour
    {
        public Rigidbody Body;
        public float Area = 10f;
        public float LiftSlope = 5.2f;
        public float ZeroLiftAngle = -3f;
        public float Incidence = 2f;
        public float StallAngle = 15f;
        public float BaseDrag = 0.025f;
        public float InducedDrag = 0.07f;
        public float MaxDeflection = 18f;
        public float Control;
        public Vector3 Wind;
        public bool ManualStep;
        public float AngleOfAttack { get; private set; }
        public float EffectiveAngle => Mathf.DeltaAngle(ZeroLiftAngle, AngleOfAttack);
        public bool Stalled => Mathf.Abs(EffectiveAngle) > StallAngle;
        public Vector3 PointVelocity { get; private set; }
        public Vector3 LiftForce { get; private set; }
        public Vector3 DragForce { get; private set; }
        public Vector3 WorldPosition => Body.position + Body.rotation * localPoint;
        private Vector3 localPoint;
        private Quaternion localRotation;

        // Запоминаем положение модуля относительно физического тела. Интерполяция Transform нужна
        // только изображению: в расчёте сил используем актуальные position/rotation Rigidbody.
        private void Awake()
        {
            localPoint = Body.transform.InverseTransformPoint(transform.position);
            localRotation = Quaternion.Inverse(Body.transform.rotation) * transform.rotation;
        }

        // Unity вызывает расчёт с постоянным шагом; тесты могут вызвать тот же Step самостоятельно.
        private void FixedUpdate() { if (!ManualStep) Step(); }

        // При движении хвоста из-за вращения GetPointVelocity автоматически учитывает ω × r.
        public void Step()
        {
            Vector3 position = WorldPosition;
            Quaternion orientation = Body.rotation * localRotation;
            PointVelocity = Body.GetPointVelocity(position) - Wind;
            Vector3 span = orientation * Vector3.right;
            Vector3 flow = Vector3.ProjectOnPlane(PointVelocity, span);
            float speed = flow.magnitude;
            LiftForce = DragForce = Vector3.zero;
            if (speed < 0.05f) { AngleOfAttack = 0; return; }
            AngleOfAttack = Mathf.Atan2(-Vector3.Dot(flow, orientation * Vector3.up),
                Vector3.Dot(flow, orientation * Vector3.forward)) * Mathf.Rad2Deg + Incidence + Control * MaxDeflection;
            AngleOfAttack = Mathf.DeltaAngle(0, AngleOfAttack);
            Coefficients(AngleOfAttack, out float cl, out float cd);
            float pressureArea = 0.5f * 1.225f * speed * speed * Area;
            Vector3 direction = flow / speed;
            // cross(V, span) перпендикулярен потоку. Знак CL определяет сторону подъёмной силы.
            LiftForce = Vector3.Cross(direction, span).normalized * (pressureArea * cl);
            DragForce = -direction * (pressureArea * cd);
            Body.AddForceAtPosition(LiftForce + DragForce, position, ForceMode.Force);
        }

        // До срыва CL линейный; после максимума падает, а дополнительное сопротивление растёт.
        public void Coefficients(float angle, out float cl, out float cd)
        {
            float effective = Mathf.DeltaAngle(ZeroLiftAngle, angle);
            float absolute = Mathf.Abs(effective);
            float peak = LiftSlope * StallAngle * Mathf.Deg2Rad;
            if (absolute <= StallAngle) cl = LiftSlope * effective * Mathf.Deg2Rad;
            else
            {
                float fraction = Mathf.Clamp01((absolute - StallAngle) / (90f - StallAngle));
                cl = Mathf.Sign(effective) * peak * Mathf.Exp(-4f * fraction);
            }
            float stallDrag = absolute > StallAngle ? 1.35f * Mathf.Pow(Mathf.Sin(absolute * Mathf.Deg2Rad), 2) : 0;
            cd = BaseDrag + InducedDrag * cl * cl + stallDrag;
        }

        // В Scene View показываем место приложения и направление действующей силы.
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(transform.position, 0.15f);
            if (Application.isPlaying) Gizmos.DrawRay(transform.position, LiftForce / 600f);
        }
    }
}
