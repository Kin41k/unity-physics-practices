using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using SimulationCourse;

public static class PracticeVerification
{
    [MenuItem("Practice 01/Verify ballistics")]
    public static string Run()
    {
        if (!Application.isPlaying) return "Enter Play Mode before running physics verification.";
        var lines = new List<string>();
        int passed = 0;
        var scene = SceneManager.CreateScene("Ballistics verification", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        var physics = scene.GetPhysicsScene();
        try
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.layer = 6; floor.transform.position = new Vector3(0, -0.5f, 80);
            floor.transform.localScale = new Vector3(400, 1, 400);
            SceneManager.MoveGameObjectToScene(floor, scene);
            var prefab = AssetDatabase.LoadAssetAtPath<QuadraticDrag>("Assets/Prefabs/Cannonball.prefab");
            foreach (float mass in new[] { 2f, 6f })
            foreach (float radius in new[] { 0.1f, 0.2f })
            foreach (Vector3 wind in new[] { Vector3.zero, new Vector3(8, 0, -3) })
            {
                var shot = UnityEngine.Object.Instantiate(prefab);
                SceneManager.MoveGameObjectToScene(shot.gameObject, scene);
                shot.SetPhysicalParams(mass, radius); shot.Wind = wind; shot.enabled = false;
                shot.gameObject.SetActive(true);
                shot.Body.interpolation = RigidbodyInterpolation.None;
                Vector3 p = new Vector3(0, 2, 0), v = Quaternion.Euler(-20, 0, 0) * Vector3.forward * 35;
                shot.Body.position = p; shot.Body.linearVelocity = v;
                float maxError = 0; Vector3 landing = Vector3.zero; bool hit = false;
                Physics.SyncTransforms();
                for (int step = 0; step < 1500; step++)
                {
                    Vector3 before = p;
                    Ballistics.Step(ref p, ref v, mass, radius, wind, 1.225f, 0.47f, 0.01f);
                    Vector3 delta = p - before;
                    bool contact = physics.SphereCast(before, radius, delta.normalized, out RaycastHit h,
                        delta.magnitude, 1 << 6, QueryTriggerInteraction.Ignore);
                    shot.ApplyPhysicsStep(); physics.Simulate(0.01f);
                    if (contact)
                    {
                        landing = before + delta.normalized * h.distance;
                        hit = true; break;
                    }
                    maxError = Mathf.Max(maxError, Vector3.Distance(p, shot.Body.position));
                }
                float groundError = Vector2.Distance(new Vector2(landing.x, landing.z),
                    new Vector2(shot.Body.position.x, shot.Body.position.z));
                bool ok = hit && maxError < 0.05f && groundError < 1f;
                if (ok) passed++;
                lines.Add($"{(ok ? "PASS" : "FAIL")} m={mass} r={radius} wind={wind}: max airborne error={maxError:F5} m; landing error={groundError:F4} m");
                UnityEngine.Object.DestroyImmediate(shot.gameObject);
            }
            var c = UnityEngine.Object.FindFirstObjectByType<CannonController>();
            Vector3 oldPosition = c.transform.position; Quaternion oldRotation = c.transform.rotation;
            c.transform.position += new Vector3(4, 0, 2); c.transform.Rotate(0, 30, 0);
            c.Trajectory.Refresh(35, 4, 0.15f);
            Vector3 first = c.Trajectory.GetComponent<LineRenderer>().GetPosition(0);
            bool follows = Vector3.Distance(first, c.Muzzle.position) < 0.0001f;
            lines.Add((follows ? "PASS" : "FAIL") + " trajectory follows moved and rotated Muzzle");
            c.transform.SetPositionAndRotation(oldPosition, oldRotation);
            c.Trajectory.Refresh(35, 4, 0.15f);
            if (follows) passed++;
            lines.Insert(0, $"{passed}/9 checks passed. Unity {Application.unityVersion}; fixed step 0.01 s.");
        }
        catch (Exception ex) { lines.Add("FAIL " + ex); }
        finally { SceneManager.UnloadSceneAsync(scene); }
        string report = string.Join("\n", lines);
        File.WriteAllText("Documentation/verification.txt", report);
        Debug.Log(report);
        return report;
    }

    [MenuItem("Practice 01/Set Game View 1280x720")]
    public static void SetGameView()
    {
        var assembly = typeof(Editor).Assembly;
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes = singleton.GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { 0 });
        var sizeType = assembly.GetType("UnityEditor.GameViewSize");
        var enumType = assembly.GetType("UnityEditor.GameViewSizeType");
        var size = Activator.CreateInstance(sizeType, new object[] { Enum.ToObject(enumType, 1), 1280, 720, "Practice 01" });
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
        int count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
        var gameView = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
        gameView.GetType().GetProperty("selectedSizeIndex").SetValue(gameView, count - 1);
        gameView.Focus();
    }
}
