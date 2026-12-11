using System.Collections.Generic;
using UnityEngine;

namespace SimulationCourse
{
    [RequireComponent(typeof(LineRenderer))]
    public class TrajectoryRenderer : MonoBehaviour
    {
        public Transform Muzzle;
        public Vector3 Wind;
        [Min(0)] public float AirDensity = 1.225f;
        [Min(0)] public float DragCoefficient = 0.47f;
        public Transform LandingMarker;
        public Vector3 EndPoint { get; private set; }
        public float FlightTime { get; private set; }
        private readonly List<Vector3> _points = new List<Vector3>(1600);
        private LineRenderer _line;

        public void Refresh(float speed, float mass, float radius)
        {
            if (!Muzzle) return;
            if (!_line) _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _points.Clear();
            Vector3 p = Muzzle.position, v = Muzzle.forward * speed;
            _points.Add(p);
            float dt = Time.fixedDeltaTime;
            FlightTime = 0;
            for (int i = 0; i < 1600; i++)
            {
                Vector3 previous = p;
                Ballistics.Step(ref p, ref v, mass, radius, Wind, AirDensity, DragCoefficient, dt);
                Vector3 delta = p - previous;
                // Ignore the cannon and flying targets: show the unobstructed ground landing.
                if (Physics.SphereCast(previous, radius, delta.normalized, out RaycastHit hit,
                    delta.magnitude, 1 << 6, QueryTriggerInteraction.Ignore))
                {
                    p = previous + delta.normalized * hit.distance;
                    _points.Add(p);
                    FlightTime += dt * hit.distance / Mathf.Max(delta.magnitude, 0.0001f);
                    break;
                }
                _points.Add(p);
                FlightTime += dt;
            }
            EndPoint = p;
            _line.positionCount = _points.Count;
            _line.SetPositions(_points.ToArray());
            if (LandingMarker) LandingMarker.position = new Vector3(p.x, 0.04f, p.z);
        }
    }
}
