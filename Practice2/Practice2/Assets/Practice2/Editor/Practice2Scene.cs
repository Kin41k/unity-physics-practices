using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using SimulationCourse.Practice2;

// Служебный генератор сцены в редакторе: создаёт объекты и связывает их компоненты.
public static class Practice2Scene
{
    public const string ScenePath = "Assets/Scenes/Practice 2.unity";
    private const string Materials = "Assets/Practice2/Materials";
    // Превращаем цвет вида RRGGBB или RRGGBBAA в Color Unity.
    private static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color result); return result; }

    // Создаём и сохраняем всю сцену заново: полигон, дрон, шесть рамок, камеру и интерфейс.
    [MenuItem("Practice 2/Create course scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Materials);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Hex("9CBCCE");
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("22384C"); RenderSettings.fogStartDistance = 48; RenderSettings.fogEndDistance = 137;

        Material floor = Mat("Deck", "304555"), turf = Mat("Ground field", "1C2C3A");
        Material ticks = Mat("Paint", "5D8A9C"), metal = Mat("Graphite", "19303E");
        Material amber = Mat("Flight orange", "ECB74C", true);
        Material cyan = Mat("Cyan marker", "57DDF7", true);
        Material pending = Glass("Gate waiting", "3BC3BE69"), active = Glass("Gate active", "32FFF2C7");
        Material passed = Glass("Gate passed", "62DDA382"), fault = Glass("Gate fault", "FF674AE0");

        var env = new GameObject("01 / Flight deck").transform;
        Box("Structural base", env, new Vector3(0, -0.85f, 55), new Vector3(190, 1, 210), turf, true);
        Box("Runway", env, new Vector3(0, -0.16f, 50), new Vector3(13, 0.32f, 120), floor, true);
        for (int i = -1; i <= 1; i += 2)
        {
            Box("Runway edge", env, new Vector3(i * 6.25f, 0.016f, 49), new Vector3(0.085f, 0.03f, 115), ticks);
            Box("Outer retaining beam", env, new Vector3(i * 10.9f, 0.24f, 51), new Vector3(0.46f, 0.55f, 118), metal);
            for (int j = 0; j < 25; j++)
            {
                float z = -6f + j * 4.7f;
                Box("Edge light", env, new Vector3(i * 6.25f, 0.045f, z), new Vector3(0.34f, 0.045f, 0.62f), cyan);
                if (j % 3 == 0)
                {
                    Box("Pylon", env, new Vector3(i * 10.9f, 0.68f, z), new Vector3(0.24f, 1.4f, 0.28f), metal);
                    Box("Pylon indicator", env, new Vector3(i * 10.9f, 1.41f, z), new Vector3(0.29f, 0.08f, 0.32f), amber);
                }
            }
        }
        for (int i = 0; i < 36; i++) Box("Centre dash", env, new Vector3(0, 0.014f, i * 3), new Vector3(0.095f, 0.025f, 1.3f), ticks);
        Pad(env, 0, amber); Pad(env, 101, cyan);
        var bg = new GameObject("02 / Perimeter").transform;
        var rng = new System.Random(37);
        for (int j = 0; j < 38; j++)
        {
            float side = j % 2 == 0 ? -1 : 1;
            float x = side * (16 + (float)rng.NextDouble()*30);
            float z = -8 + (float)rng.NextDouble()*133;
            float h = 0.9f + (float)rng.NextDouble()*3.6f;
            Box("Utility block", bg, new Vector3(x, h / 2 - 0.33f, z), new Vector3(2.6f+(float)rng.NextDouble()*3, h, 4.2f), j % 3 == 0 ? metal : floor);
        }

        var sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.8f; sun.color = Hex("D8ECFF"); sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(39, -31, 0);

        // Вся физика дрона находится на одном корневом объекте с одним Rigidbody.
        var drone = new GameObject("Drone");
        drone.transform.position = new Vector3(0, 3.15f, 0);
        var hull = drone.AddComponent<SphereCollider>(); hull.radius = 0.69f;
        var rb = drone.AddComponent<Rigidbody>(); rb.mass = 1.2f; rb.linearDamping = 0.9f; rb.angularDamping = 0.75f;
        rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var lift = drone.AddComponent<DroneLift>(); lift.Throttle = 0.5f;
        var attitude = drone.AddComponent<DroneManualAttitude>();
        var level = drone.AddComponent<DroneAutoLevel>();
        var so = new SerializedObject(attitude); so.FindProperty("autoLevel").objectReferenceValue = level; so.ApplyModifiedPropertiesWithoutUndo();
        var pilot = drone.AddComponent<DronePilot>();
        var relay = drone.AddComponent<DroneGateContact>();
        AddDroneModel(drone, lift);

        var course = new GameObject("GateCourse").AddComponent<GateCourse>();
        course.Vehicle = rb; course.Hull = hull; course.Gates = new Gate[6];
        // Проёмы стоят на разных высотах с небольшим смещением вбок.
        float[] heights = { 3.15f, 4.45f, 2.95f, 4.9f, 3.5f, 4.25f };
        float[] offsets = { 0, 0.8f, -0.65f, 0.6f, -0.5f, 0 };
        for (int i = 0; i < heights.Length; i++)
        {
            var gate = new GameObject($"Frame {i + 1:00}").AddComponent<Gate>();
            gate.transform.SetParent(course.transform, false);
            gate.transform.localPosition = new Vector3(offsets[i], heights[i], 16 + i * 15);
            gate.Waiting = pending; gate.Active = active; gate.Passed = passed; gate.Fault = fault;
            Transform g = gate.transform;
            gate.Bars = new[] {
                Box("Left", g, new Vector3(-2.65f,0,0), new Vector3(0.3f,4.6f,0.3f), pending,true).GetComponent<Renderer>(),
                Box("Right", g, new Vector3(2.65f,0,0), new Vector3(0.3f,4.6f,0.3f), pending,true).GetComponent<Renderer>(),
                Box("Top", g, new Vector3(0,2.15f,0), new Vector3(5,0.3f,0.3f), pending,true).GetComponent<Renderer>(),
                Box("Bottom", g, new Vector3(0,-2.15f,0), new Vector3(5,0.3f,0.3f), pending,true).GetComponent<Renderer>()
            };
            var plate = Box("Number plate", g, new Vector3(0,2.65f,0), new Vector3(1.5f,0.72f,0.17f), metal);
            var number = new GameObject("Number").AddComponent<TextMesh>();
            number.transform.SetParent(plate, false); number.transform.localScale = new Vector3(1 / 1.5f, 1 / 0.72f, 1 / 0.17f);
            number.transform.localPosition = new Vector3(0,0,-0.53f);
            number.text = (i + 1).ToString("00"); number.anchor = TextAnchor.MiddleCenter;
            number.alignment = TextAlignment.Center; number.fontSize = 64; number.characterSize = 0.08f; number.color = Color.white;
            gate.Indicators = new[] {
                Box("Left marker",g,new Vector3(-0.99f,2.65f,0),new Vector3(0.25f,0.16f,0.2f),pending).GetComponent<Renderer>(),
                Box("Right marker",g,new Vector3(0.99f,2.65f,0),new Vector3(0.25f,0.16f,0.2f),pending).GetComponent<Renderer>()
            };
            float supportHeight = heights[i] - 2.3f;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int v = -1; v <= 1; v += 2)
                {
                    Box("Corner casing", g, new Vector3(s * 2.70f, v * 2.20f, 0),
                        new Vector3(0.4f, 0.4f, 0.34f), metal);
                    Box("Corner light", g, new Vector3(s * 2.70f, v * 2.20f, -0.177f),
                        new Vector3(0.24f, 0.24f, 0.022f), cyan);
                }
                Box("Support", g, new Vector3(s * 2.65f,-heights[i] + supportHeight * 0.5f,0),
                    new Vector3(0.23f,supportHeight,0.24f), metal);
                Box("Foot", g, new Vector3(s * 2.65f,-heights[i] + 0.07f,0),new Vector3(0.9f,0.14f,1.2f),metal);
            }
            course.Gates[i] = gate; gate.SetState(i == 0 ? 1 : 0);
        }
        // Назначаем ссылки между компонентами, как при ручной настройке через Inspector.
        pilot.Body = rb; pilot.Lift = lift; pilot.Attitude = attitude; pilot.AutoLevel = level; pilot.Course = course;
        relay.Course = course;
        var hud = new GameObject("Flight HUD").AddComponent<DroneHud>(); hud.Pilot = pilot; hud.Course = course;
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera"; camera.fieldOfView = 57; camera.farClipPlane = 180;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Hex("22384C");
        camera.transform.position = drone.transform.position + new Vector3(0, 2.6f, -7.4f);
        camera.transform.LookAt(drone.transform.position + new Vector3(0,0.55f,9f));
        camera.gameObject.AddComponent<AudioListener>();
        camera.gameObject.AddComponent<DroneCamera>().Follow = drone.transform;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "Drone Gate Course - Practice 2";
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.runInBackground = true;
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = drone;
        if (SceneView.lastActiveSceneView)
            SceneView.lastActiveSceneView.LookAt(new Vector3(0, 3, 29), Quaternion.Euler(28, -28, 0), 55);
        Directory.CreateDirectory("Documentation");
        File.WriteAllText("Documentation/scene-build.txt", ScenePath + "\n6 gates; 1 Rigidbody");
    }

    // Добавляем внешнюю модель, подгоняем размер и создаём центры вращения четырёх винтов.
    private static void AddDroneModel(GameObject drone, DroneLift lift)
    {
        const string art = "Assets/Practice2/Art/";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(art + "Drone-NateGazzard.fbx");
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(art + "DronePalette.png");
        if (!source || !texture) throw new InvalidOperationException("Drone model or palette is missing.");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(source, drone.transform);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Visual / Drone by NateGazzard";
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        float factor = 1.22f / Mathf.Max(bounds.size.x, bounds.size.z);
        model.transform.localScale *= factor;
        model.transform.localPosition -= (bounds.center - drone.transform.position) * factor;
        var mat = Mat("Drone texture palette", "FFFFFF");
        mat.SetTexture("_BaseMap", texture);
        mat.SetFloat("_Smoothness", 0.25f);
        foreach (var renderer in renderers) renderer.sharedMaterial = mat;

        var rotors = new System.Collections.Generic.List<Transform>(4);
        foreach (var renderer in renderers)
        {
            if (!renderer.name.StartsWith("Rotor_", StringComparison.Ordinal)) continue;
            var pivot = new GameObject(renderer.name + " pivot").transform;
            pivot.SetParent(drone.transform, false);
            pivot.position = renderer.bounds.center;
            renderer.transform.SetParent(pivot, true);
            rotors.Add(pivot);
        }
        if (rotors.Count != 4) throw new InvalidOperationException("Expected four rotor meshes in the drone asset.");
        var visual = drone.AddComponent<DroneVisual>(); visual.Lift = lift; visual.Rotors = rotors.ToArray();
    }

    // Создаём или обновляем полупрозрачный материал рамки на собственном шейдере.
    private static Material Glass(string name, string color)
    {
        string path = Materials + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(Shader.Find("Practice 2/Gate glass"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = Shader.Find("Practice 2/Gate glass");
        mat.SetColor("_BaseColor", Hex(color));
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Создаём или переиспользуем обычный URP-материал; unlit отключает влияние освещения.
    private static Material Mat(string name, string color, bool unlit = false)
    {
        string path = Materials + "/" + name + ".mat";
        Material result = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!result)
        {
            result = new Material(Shader.Find("Universal Render Pipeline/" + (unlit ? "Unlit" : "Lit")));
            AssetDatabase.CreateAsset(result, path);
        }
        result.color = Hex(color); EditorUtility.SetDirty(result); return result;
    }

    // Удобное создание прямоугольной детали из куба; solid сохраняет коллайдер.
    private static Transform Box(string name, Transform parent, Vector3 p, Vector3 scale, Material material, bool solid = false) =>
        Primitive(PrimitiveType.Cube, name, parent, p, scale, material, solid);

    // Создаём примитив, задаём родителя, размеры и материал; у декора убираем коллайдер.
    private static Transform Primitive(PrimitiveType type, string name, Transform parent, Vector3 p, Vector3 scale, Material mat, bool solid = false)
    {
        GameObject o = GameObject.CreatePrimitive(type);
        o.name = name; o.transform.SetParent(parent, false); o.transform.localPosition = p; o.transform.localScale = scale;
        o.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
        return o.transform;
    }

    // Рисуем квадратную разметку стартовой или финишной площадки четырьмя полосами.
    private static void Pad(Transform parent, float z, Material material)
    {
        Box("Pad side", parent,new Vector3(-2.1f,0.03f,z),new Vector3(0.12f,0.03f,4.2f),material);
        Box("Pad side", parent,new Vector3(2.1f,0.03f,z),new Vector3(0.12f,0.03f,4.2f),material);
        Box("Pad edge", parent,new Vector3(0,0.03f,z-2.1f),new Vector3(4.3f,0.03f,0.12f),material);
        Box("Pad edge", parent,new Vector3(0,0.03f,z+2.1f),new Vector3(4.3f,0.03f,0.12f),material);
    }
}
