#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SimulationCourse
{
    // Optional acceptance probe, attached only by the editor during verification.
    public class PracticePlayProbe : MonoBehaviour
    {
        private readonly List<string> _lines = new List<string>();
        private Keyboard _keyboard;
        private void Check(bool condition, string text) { _lines.Add((condition ? "PASS " : "FAIL ") + text); }
        private IEnumerator Start()
        {
            var cannon = FindFirstObjectByType<CannonController>();
            var spawner = FindFirstObjectByType<TargetSpawner>();
            yield return new WaitForSeconds(0.2f);
            var targets = FindObjectsByType<FlyingTarget>(FindObjectsSortMode.None);
            Check(targets.Length == spawner.MaxTargets, "target population cap");
            foreach (var t in targets)
            {
                var rb = t.GetComponent<Rigidbody>();
                Check(t.Mass >= 1 && t.Mass <= 5 && t.Radius >= 0.4f && t.Radius <= 1
                    && Mathf.Abs(t.transform.lossyScale.x * t.GetComponent<SphereCollider>().radius - t.Radius) < 0.0001f
                    && !rb.useGravity && Mathf.Abs(rb.linearVelocity.y) < 0.001f
                    && Mathf.Abs(rb.mass - t.Mass) < 0.0001f, "target mass, radius, collider, horizontal flight");
                t.GetComponent<Collider>().enabled = false;
            }
            _keyboard = InputSystem.AddDevice<Keyboard>("Practice verification keyboard");
            Vector3 before = cannon.transform.position; Quaternion rotation = cannon.transform.rotation;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W, Key.D, Key.E));
            yield return new WaitForSeconds(0.35f);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState()); yield return null;
            Check(cannon.transform.position.x > before.x + 0.5f && cannon.transform.position.z > before.z + 0.5f
                && Quaternion.Angle(rotation, cannon.transform.rotation) > 4, "W/D movement and E rotation via Input System");
            cannon.ResetRange(); yield return null;
            float mass = cannon.NextMass, radius = cannon.NextRadius;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Space)); yield return null; yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState()); yield return null;
            var shots = FindObjectsByType<QuadraticDrag>(FindObjectsSortMode.None);
            var shot = shots.Length > 0 ? shots[0] : null;
            Check(cannon.Shots == 1 && shot && Mathf.Abs(shot.Mass - mass) < 0.0001f
                && Mathf.Abs(shot.Radius - radius) < 0.0001f, "Space fires exact mass and radius from preview");
            Check(Mathf.Abs(cannon.NextMass - mass) + Mathf.Abs(cannon.NextRadius - radius) > 0.00001f,
                "next pair is rolled immediately after firing");
            yield return new WaitForSeconds(3.2f);
            Check(cannon.LastLandingError >= 0 && cannon.LastLandingError < 1f && cannon.Hits == 0,
                $"real ground landing error={cannon.LastLandingError:F4} m; ground does not count as a hit");
            foreach (var t in targets) if (t) t.GetComponent<Collider>().enabled = true;
            // Put a stationary test target in the path; let actual Rigidbody collision callbacks count it.
            var test = Instantiate(spawner.TargetPrefab, cannon.Muzzle.position + cannon.Muzzle.forward * 6,
                Quaternion.identity);
            test.gameObject.SetActive(true); test.Initialize(3, 0.9f, Vector3.zero, 5);
            var aimedShot = cannon.Fire();
            yield return new WaitForSeconds(0.35f);
            Check(cannon.Hits == 1 && aimedShot && aimedShot.HasHit && test.WasHit,
                "real projectile/target collision counts once and marks target");
            Check(!aimedShot.TryRegisterHit(test) && cannon.Hits == 1, "duplicate contact rejected");
            yield return new WaitForSeconds(0.8f);
            Check(!test, "hit target is removed");
            var expiring = Instantiate(spawner.TargetPrefab, new Vector3(0, 20, 30), Quaternion.identity);
            expiring.gameObject.SetActive(true); expiring.Initialize(1, 0.4f, Vector3.right * 2, 0.15f);
            yield return new WaitForSeconds(0.3f); Check(!expiring, "missed target lifetime expires");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.R)); yield return null; yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState()); yield return null;
            Check(cannon.Shots == 0 && cannon.Hits == 0 && cannon.transform.position == before, "R resets cannon and counters");
            InputSystem.RemoveDevice(_keyboard); _keyboard = null;
            File.WriteAllLines("Documentation/play-verification.txt", _lines);
            Debug.Log("PRACTICE acceptance:\n" + string.Join("\n", _lines));
            Destroy(this);
        }
        private void OnDestroy() { if (_keyboard != null && _keyboard.added) InputSystem.RemoveDevice(_keyboard); }
    }
}
#endif
