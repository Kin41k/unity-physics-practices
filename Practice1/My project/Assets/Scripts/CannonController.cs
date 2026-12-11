using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    public class CannonController : MonoBehaviour
    {
        public Transform Muzzle;
        public TrajectoryRenderer Trajectory;
        public QuadraticDrag ProjectilePrefab;
        public Transform BarrelPivot;
        public Vector2 MassRange = new Vector2(2, 6);
        public Vector2 RadiusRange = new Vector2(0.1f, 0.2f);
        public float MuzzleSpeed = 35;
        public float MoveSpeed = 7;
        public float TurnSpeed = 45;
        public float Elevation = 20;
        [SerializeField] private float _nextMass;
        [SerializeField] private float _nextRadius;
        public float NextMass => _nextMass;
        public float NextRadius => _nextRadius;
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public float LastMass { get; private set; }
        public float LastRadius { get; private set; }
        public float LastLandingError { get; private set; } = -1;
        private float _nextFire;
        private Vector3 _start;
        private Quaternion _startRotation;

        private void Start()
        {
            _start = transform.position;
            _startRotation = transform.rotation;
            RollNextShot();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                Vector3 move = new Vector3((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                    0, (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                transform.position += Vector3.ClampMagnitude(move, 1) * MoveSpeed * Time.deltaTime;
                Vector3 p = transform.position;
                p.x = Mathf.Clamp(p.x, -28, 28); p.z = Mathf.Clamp(p.z, -8, 20);
                transform.position = p;
                float turn = (k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0);
                transform.Rotate(Vector3.up, turn * TurnSpeed * Time.deltaTime, Space.World);
                Elevation = Mathf.Clamp(Elevation + ((k.upArrowKey.isPressed ? 1 : 0)
                    - (k.downArrowKey.isPressed ? 1 : 0)) * 20 * Time.deltaTime, 8, 60);
                if (k.rKey.wasPressedThisFrame) ResetRange();
            }
            BarrelPivot.localRotation = Quaternion.Euler(-Elevation, 0, 0);
            Trajectory.Refresh(MuzzleSpeed, _nextMass, _nextRadius);
            if (k != null && k.spaceKey.wasPressedThisFrame) Fire();
        }

        public void RollNextShot()
        {
            _nextMass = Random.Range(Mathf.Max(0.01f, MassRange.x), Mathf.Max(MassRange.x, MassRange.y));
            _nextRadius = Random.Range(Mathf.Max(0.01f, RadiusRange.x), Mathf.Max(RadiusRange.x, RadiusRange.y));
            Trajectory.Refresh(MuzzleSpeed, _nextMass, _nextRadius);
        }

        public QuadraticDrag Fire()
        {
            if (Time.time < _nextFire || !ProjectilePrefab) return null;
            _nextFire = Time.time + 0.25f;
            // Capture exactly the pair currently displayed by the preview, before rolling again.
            LastMass = _nextMass; LastRadius = _nextRadius;
            Trajectory.Refresh(MuzzleSpeed, LastMass, LastRadius);
            QuadraticDrag shot = Instantiate(ProjectilePrefab, Muzzle.position, Quaternion.identity);
            shot.name = $"Ядро {Shots + 1} · {LastMass:F2} kg · {LastRadius:F3} m";
            shot.SetPhysicalParams(LastMass, LastRadius);
            shot.Wind = Trajectory.Wind;
            shot.AirDensity = Trajectory.AirDensity;
            shot.DragCoefficient = Trajectory.DragCoefficient;
            shot.PredictedLanding = Trajectory.EndPoint;
            shot.gameObject.SetActive(true);
            shot.Launch(this, Muzzle.forward * MuzzleSpeed);
            Shots++;
            RollNextShot();
            return shot;
        }

        public void RegisterHit() { Hits++; }
        public void ReportLanding(float error) { LastLandingError = error; }

        public void ResetRange()
        {
            foreach (QuadraticDrag shot in FindObjectsByType<QuadraticDrag>(FindObjectsSortMode.None))
                if (shot != ProjectilePrefab) Destroy(shot.gameObject);
            transform.SetPositionAndRotation(_start, _startRotation);
            Elevation = 20;
            Shots = Hits = 0; LastMass = LastRadius = 0; LastLandingError = -1;
            RollNextShot();
        }
    }
}
