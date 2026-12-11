using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using SimulationCourse;

[InitializeOnLoad]
public static class PracticeSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/01-CannonAndTargets.unity";
    static PracticeSceneBuilder() { EditorApplication.delayCall += AutoBuild; }
    private static void AutoBuild()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(ScenePath)) Build();
    }

    [MenuItem("Practice 01/Build scene")]
    public static void Build()
    {
        try
        {
            Directory.CreateDirectory("Assets/Materials");
            Directory.CreateDirectory("Assets/Prefabs");
            // The user's original empty scene remains available as SampleScene.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Time.fixedDeltaTime = 0.01f;
            PlayerSettings.runInBackground = true;
            PlayerSettings.productName = "Пушка и мишени — Практика 01";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            Physics.gravity = new Vector3(0, -9.81f, 0);
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            settings.FindProperty("layers").GetArrayElementAtIndex(6).stringValue = "Ground";
            settings.ApplyModifiedProperties();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.61f, 0.7f, 0.8f);
            RenderSettings.skybox = null;
            var floor = Mat("Floor", new Color(0.12f, 0.22f, 0.27f));
            var grid = Mat("Grid", new Color(0.21f, 0.36f, 0.4f));
            var orange = Mat("Safety orange", new Color(1, 0.47f, 0.14f));
            var teal = Mat("Trajectory", new Color(0.25f, 1, 0.8f), true);
            var dark = Mat("Steel", new Color(0.07f, 0.1f, 0.13f));
            var ground = Cube("Ground", new Vector3(0, -0.5f, 40), new Vector3(180, 1, 200), floor);
            ground.layer = 6;
            var environment = new GameObject("Range markings");
            for (int x = -60; x <= 60; x += 10)
                VisualCube("Grid X", new Vector3(x, 0.006f, 40), new Vector3(0.035f, 0.01f, 160), grid, environment.transform);
            for (int z = -10; z <= 110; z += 10)
            {
                VisualCube("Grid Z", new Vector3(0, 0.006f, z), new Vector3(120, 0.01f, 0.035f), grid, environment.transform);
                if (z > 0) GroundLabel(z + " м", new Vector3(-17, 0.03f, z), environment.transform);
            }
            VisualCube("Firing line", new Vector3(0, 0.02f, -2), new Vector3(60, 0.02f, 0.2f), orange, environment.transform);
            for (int i = -1; i <= 1; i += 2)
                VisualCube("Lane border", new Vector3(i * 25, 0.03f, 45), new Vector3(0.13f, 0.04f, 90), orange, environment.transform);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.5f;
            sun.transform.rotation = Quaternion.Euler(48, -32, 0); sun.shadows = LightShadows.Soft;
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera"; camera.backgroundColor = new Color(0.08f, 0.14f, 0.19f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(40, 35, -27);
            camera.transform.LookAt(new Vector3(-4, 4, 34));
            camera.transform.LookAt(new Vector3(-6, 4, 29));
            camera.orthographic = true; camera.orthographicSize = 28;
            camera.farClipPlane = 350; camera.gameObject.AddComponent<AudioListener>();

            var cannon = new GameObject("Cannon").AddComponent<CannonController>();
            var pivot = new GameObject("BarrelPivot").transform;
            pivot.SetParent(cannon.transform, false); pivot.localPosition = new Vector3(0, 1.915f, 0);
            // Split the original asset's metal barrel from its carriage, retaining the original UVs.
            AddModel("Assets/Art/Kenney/Pirate/cannon-mobile.fbx", cannon.transform,
                "Assets/Art/Kenney/Pirate/Textures/colormap.png", 3.8f, Quaternion.identity, false);
            SplitBarrel(cannon.transform, pivot);
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(pivot, false); muzzle.localPosition = new Vector3(0, 0, 2.15f);
            pivot.localRotation = Quaternion.Euler(-20, 0, 0);
            cannon.BarrelPivot = pivot; cannon.Muzzle = muzzle;

            var preview = new GameObject("TrajectoryRenderer").AddComponent<TrajectoryRenderer>();
            preview.transform.SetParent(cannon.transform, false); preview.Muzzle = muzzle;
            var line = preview.GetComponent<LineRenderer>(); line.sharedMaterial = teal;
            line.startWidth = 0.18f; line.endWidth = 0.12f;
            line.numCapVertices = 3;
            var marker = new GameObject("Predicted landing");
            var ring = marker.AddComponent<LineRenderer>(); ring.sharedMaterial = teal;
            ring.loop = true; ring.useWorldSpace = false; ring.widthMultiplier = 0.1f; ring.positionCount = 64;
            for (int i = 0; i < 64; i++) ring.SetPosition(i, new Vector3(Mathf.Cos(i * Mathf.PI / 32), 0, Mathf.Sin(i * Mathf.PI / 32)) * 0.7f);
            preview.LandingMarker = marker.transform; cannon.Trajectory = preview;

            var ball = new GameObject("Cannonball"); ball.AddComponent<SphereCollider>();
            ball.AddComponent<Rigidbody>(); var drag = ball.AddComponent<QuadraticDrag>();
            AddModel("Assets/Art/Kenney/Pirate/cannon-ball.fbx", ball.transform,
                "Assets/Art/Kenney/Pirate/Textures/colormap.png", 1, Quaternion.identity, true);
            var trail = ball.AddComponent<TrailRenderer>(); trail.sharedMaterial = orange;
            trail.time = 0.9f; trail.startWidth = 0.08f; trail.endWidth = 0;
            trail.minVertexDistance = 0.08f;
            ball.SetActive(false);
            cannon.ProjectilePrefab = PrefabUtility.SaveAsPrefabAsset(ball, "Assets/Prefabs/Cannonball.prefab").GetComponent<QuadraticDrag>();
            UnityEngine.Object.DestroyImmediate(ball);
            var target = new GameObject("FlyingTarget"); target.AddComponent<SphereCollider>();
            target.AddComponent<Rigidbody>(); target.AddComponent<FlyingTarget>();
            AddModel("Assets/Art/Kenney/Blaster/target-small.fbx", target.transform,
                "Assets/Art/Kenney/Blaster/Textures/colormap.png", 1, Quaternion.identity, true);
            target.SetActive(false);
            var targetPrefab = PrefabUtility.SaveAsPrefabAsset(target, "Assets/Prefabs/FlyingTarget.prefab");
            UnityEngine.Object.DestroyImmediate(target);
            var spawner = new GameObject("TargetSpawner").AddComponent<TargetSpawner>();
            spawner.TargetPrefab = targetPrefab.GetComponent<FlyingTarget>();
            var hud = new GameObject("HUD").AddComponent<RangeHUD>(); hud.Cannon = cannon; hud.Spawner = spawner;
            camera.gameObject.AddComponent<RangeCamera>().Cannon = cannon;
            Physics.SyncTransforms();
            preview.Refresh(35, 4, 0.15f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = cannon.gameObject;
            if (SceneView.lastActiveSceneView)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0, 4, 25), Quaternion.Euler(30, -25, 0), 55);
            Directory.CreateDirectory("Documentation");
            File.WriteAllText("Documentation/scene-build.txt", "Scene created successfully " + DateTime.Now);
            Debug.Log("PRACTICE 01: scene built successfully.");
        }
        catch (Exception e) { File.WriteAllText("Documentation/scene-build.txt", e.ToString()); Debug.LogException(e); }
    }

    private static Material Mat(string name, Color color, bool unlit = false)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.color = color; return m;
    }
    private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
        go.transform.position = position; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = material; return go;
    }
    private static void VisualCube(string name, Vector3 p, Vector3 s, Material m, Transform parent)
    { var go = Cube(name, p, s, m); UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); go.transform.SetParent(parent); }
    private static void GroundLabel(string value, Vector3 position, Transform parent)
    {
        var label = new GameObject("Distance " + value).AddComponent<TextMesh>();
        label.text = value; label.fontSize = 48; label.characterSize = 0.14f;
        label.color = new Color(0.55f, 0.73f, 0.75f); label.anchor = TextAnchor.MiddleCenter;
        label.transform.SetParent(parent); label.transform.position = position;
        label.transform.rotation = Quaternion.Euler(90, 0, 0);
    }
    private static void AddModel(string path, Transform parent, string texturePath, float size, Quaternion rotation, bool center)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!source) throw new Exception("Missing model: " + path);
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(source);
        visual.name = "Visual (Kenney)"; visual.transform.SetParent(parent, false);
        visual.transform.localRotation = rotation;
        // World bounds are used only before the object is scaled; all physics stays on the parent.
        var renderers = visual.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        float factor = size / Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        visual.transform.localScale *= factor;
        Vector3 offset = center ? bounds.center - parent.position : new Vector3(bounds.center.x - parent.position.x, bounds.min.y - parent.position.y, bounds.center.z - parent.position.z);
        visual.transform.position -= offset * factor;
        var material = Mat(path.Contains("Blaster") ? "Kenney Target" : "Kenney Pirate", Color.white);
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        foreach (var r in renderers) r.sharedMaterial = material;
    }

    private static void SplitBarrel(Transform cannon, Transform pivot)
    {
        var source = cannon.GetComponentInChildren<MeshFilter>();
        Mesh mesh = source.sharedMesh;
        var barrelTriangles = new List<int>(); var carriageTriangles = new List<int>();
        Vector3[] vertices = mesh.vertices; Vector2[] uv = mesh.uv; int[] triangles = mesh.triangles;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            bool barrel = true;
            for (int j = 0; j < 3; j++)
            {
                int index = triangles[i + j];
                Vector3 p = cannon.InverseTransformPoint(source.transform.TransformPoint(vertices[index]));
                bool metal = Mathf.Abs(uv[index].x - 0.34375f) < 0.02f || uv[index].x < 0.15f;
                barrel &= metal && Mathf.Abs(p.x) < 0.84f && p.y > 1.3f;
            }
            var destination = barrel ? barrelTriangles : carriageTriangles;
            destination.Add(triangles[i]); destination.Add(triangles[i + 1]); destination.Add(triangles[i + 2]);
        }
        Directory.CreateDirectory("Assets/Art/Adapted");
        Mesh carriage = UnityEngine.Object.Instantiate(mesh); carriage.triangles = carriageTriangles.ToArray();
        Mesh barrelMesh = UnityEngine.Object.Instantiate(mesh); barrelMesh.triangles = barrelTriangles.ToArray();
        SaveMesh(carriage, "Assets/Art/Adapted/Carriage.asset");
        SaveMesh(barrelMesh, "Assets/Art/Adapted/Barrel.asset");
        source.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Adapted/Carriage.asset");
        var go = new GameObject("Kenney barrel (articulated)");
        go.transform.SetParent(source.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Adapted/Barrel.asset");
        go.AddComponent<MeshRenderer>().sharedMaterial = source.GetComponent<Renderer>().sharedMaterial;
        go.transform.SetParent(pivot, true);
    }
    private static void SaveMesh(Mesh mesh, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing) { EditorUtility.CopySerialized(mesh, existing); UnityEngine.Object.DestroyImmediate(mesh); }
        else AssetDatabase.CreateAsset(mesh, path);
    }
}
