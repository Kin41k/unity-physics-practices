using System.Collections.Generic;
using UnityEngine;

namespace SimulationCourse
{
    public class TargetSpawner : MonoBehaviour
    {
        public FlyingTarget TargetPrefab;
        public int MaxTargets = 6;
        public float SpawnInterval = 1.7f;
        public float Lifetime = 15;
        public Vector2 MassRange = new Vector2(1, 5);
        public Vector2 RadiusRange = new Vector2(0.4f, 1);
        public Vector2 SpeedRange = new Vector2(2, 5);
        public Vector3 ZoneCenter = new Vector3(0, 8, 40);
        public Vector3 ZoneSize = new Vector3(24, 3, 16);
        private readonly List<FlyingTarget> _targets = new List<FlyingTarget>();
        private float _nextSpawn;
        public int AliveCount { get { _targets.RemoveAll(t => !t); return _targets.Count; } }

        private void Start() { for (int i = 0; i < MaxTargets; i++) Spawn(); }
        private void Update()
        {
            if (Time.time < _nextSpawn) return;
            _nextSpawn = Time.time + SpawnInterval;
            if (AliveCount < MaxTargets) Spawn();
        }
        public FlyingTarget Spawn()
        {
            if (!TargetPrefab || AliveCount >= MaxTargets) return null;
            Vector3 p = ZoneCenter + new Vector3(Random.Range(-0.5f, 0.5f) * ZoneSize.x,
                Random.Range(-0.5f, 0.5f) * ZoneSize.y, Random.Range(-0.5f, 0.5f) * ZoneSize.z);
            FlyingTarget t = Instantiate(TargetPrefab, p, Quaternion.identity);
            t.gameObject.SetActive(true);
            float direction = p.x >= ZoneCenter.x ? -1 : 1;
            t.Initialize(Random.Range(MassRange.x, MassRange.y), Random.Range(RadiusRange.x, RadiusRange.y),
                Vector3.right * (direction * Random.Range(SpeedRange.x, SpeedRange.y)), Lifetime);
            _targets.Add(t);
            return t;
        }
    }
}
