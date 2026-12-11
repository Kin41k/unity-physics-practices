using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using SimulationCourse.Practice3;

// Генератор исходной сцены. Во время игры используются уже сохранённые объекты и материалы.
public static class PlaneSceneBuilder
{
    public const string ScenePath = "Assets/Scenes/Practice 3.unity";
    private const string Root = "Assets/Practice3/";
    private static Material cream, amber, navy, metal, rubber, glass, red;
    private static PhysicsMaterial groundFriction;

    // Собираем биплан, аэродинамические модули, полосу, окружение и HUD.
    [MenuItem("Practice 3/Create aircraft scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Root + "Materials");
        Directory.CreateDirectory(Root + "Art");
        Directory.CreateDirectory("Documentation");
        CreateInput();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        cream = Mat("Ivory fabric", "EFE4C5"); amber = Mat("Golden wings", "E6AD3B");
        navy = Mat("Midnight blue", "183B50"); metal = Mat("Brushed aluminium", "87989A");
        rubber = Mat("Tyres", "18232B"); glass = Mat("Canopy blue", "80BDCB");
        red = Mat("Signal red", "C14C40");
        Material grass = Mat("Airfield grass", "77906B"), asphalt = Mat("Runway asphalt", "394D53");
        Material paint = Mat("Runway markings", "EEE9D9"), soil = Mat("Farmland", "B4A17A");
        groundFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Root + "Materials/Runway.asset");
        if (!groundFriction)
        {
            groundFriction = new PhysicsMaterial("Low friction runway and wheels");
            AssetDatabase.CreateAsset(groundFriction, Root + "Materials/Runway.asset");
        }
        groundFriction.staticFriction = 0.015f; groundFriction.dynamicFriction = 0.01f;
        groundFriction.frictionCombine = PhysicsMaterialCombine.Minimum; groundFriction.bounciness = 0;
        EditorUtility.SetDirty(groundFriction);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ColorHex("BFDEF1");
        RenderSettings.ambientEquatorColor = ColorHex("A8B9B8");
        RenderSettings.ambientGroundColor = ColorHex("617360");
        RenderSettings.fog = true; RenderSettings.fogColor = ColorHex("B9D2D7");
        RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 650; RenderSettings.fogEndDistance = 2200;
        var sun = new GameObject("Sun / late morning").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.65f; sun.color = ColorHex("FFF0D0");
        sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(38, -35, 0);

        Transform environment = new GameObject("01 / Aerodrome").transform;
        var terrain = Box("Ground", environment, new Vector3(0, -1, 800), new Vector3(8000, 2, 8000), grass, true);
        terrain.gameObject.layer = 8; terrain.GetComponent<Collider>().sharedMaterial = groundFriction;
        var runway = Box("Runway 03 / 1600 m", environment, new Vector3(0, 0.018f, 690), new Vector3(38, 0.035f, 1600), asphalt, true);
        runway.gameObject.layer = 8; runway.GetComponent<Collider>().sharedMaterial = groundFriction;
        for (int i = 0; i < 53; i++)
        {
            float z = -60 + i * 30;
            Box("Centreline", environment, new Vector3(0, 0.042f, z), new Vector3(0.35f, 0.02f, 12), paint);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Box("Runway edge", environment, new Vector3(s * 17.9f, 0.042f, 690), new Vector3(0.25f, 0.02f, 1595), paint);
            for (int i = 0; i < 45; i++)
            {
                float z = -90 + i * 36;
                Box("Edge post", environment, new Vector3(s * 20.5f, 0.17f, z), new Vector3(0.15f, 0.32f, 0.15f), navy);
                Box("Edge lens", environment, new Vector3(s * 20.5f, 0.35f, z), new Vector3(0.2f, 0.08f, 0.2f), glass);
            }
            for (int j = 0; j < 5; j++) Box("Threshold stripe", environment,
                new Vector3(s * (3 + j * 2.5f), 0.043f, -72), new Vector3(1.2f, 0.02f, 18), paint);
        }
        Transform scenery = new GameObject("02 / Farm and hangars").transform;
        for (int i = 0; i < 3; i++)
        {
            float z = 25 + i * 38;
            Box("Hangar", scenery, new Vector3(-65, 5, z), new Vector3(26, 10, 28), cream);
            Box("Hangar roof", scenery, new Vector3(-65, 10.1f, z), new Vector3(28, 0.6f, 30), navy);
            Box("Hangar door", scenery, new Vector3(-51.9f, 4, z), new Vector3(0.12f, 7.5f, 19), metal);
        }
        Label("AERODROME / 03", scenery, new Vector3(-51.6f, 9.1f, 25), Quaternion.Euler(0, -90, 0), 0.17f, navy);
        for (int i = 0; i < 17; i++)
        {
            float z = -80 + i * 130;
            for (int s = -1; s <= 1; s += 2)
                Box("Crop field", scenery, new Vector3(s * (210 + i % 3 * 140), 0.007f, z), new Vector3(150, 0.01f, 100), i % 2 == 0 ? soil : amber);
        }
        var rng = new System.Random(77);
        for (int i = 0; i < 100; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * (100 + (float)rng.NextDouble() * 450);
            float z = -200 + (float)rng.NextDouble() * 2000;
            float h = 5 + (float)rng.NextDouble() * 5;
            Cylinder("Tree trunk", scenery, new Vector3(x, h * 0.25f, z), new Vector3(0.65f, h * 0.25f, 0.65f), soil);
            Sphere("Tree crown", scenery, new Vector3(x, h * 0.7f, z), new Vector3(5, h * 0.7f, 5), grass);
        }

        var plane = new GameObject("Kukuruznik / 500 kg");
        plane.transform.position = new Vector3(0, 1.16f, 0);
        var rb = plane.AddComponent<Rigidbody>(); rb.mass = 500; rb.linearDamping = 0.025f; rb.angularDamping = 0.08f;
        var fuselage = plane.AddComponent<BoxCollider>(); fuselage.center = new Vector3(0, 0, -0.5f); fuselage.size = new Vector3(1.05f, 1.0f, 5.4f);
        var airframe = plane.AddComponent<PlaneAirframe>(); airframe.Body = rb;
        var engine = plane.AddComponent<PlaneEngine>(); engine.Body = rb;
        var controller = plane.AddComponent<PlaneController>(); controller.Airframe = airframe; controller.Engine = engine;
        controller.Actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "Input/Plane.inputactions");
        Transform modules = new GameObject("Aerodynamic modules / inspect these").transform;
        modules.SetParent(plane.transform, false);
        controller.LeftWing = Surface("Left wing / both decks", modules, rb, new Vector3(-2.7f, 0.25f, -0.12f), 11, 5.2f, -3, 2, 4);
        controller.RightWing = Surface("Right wing / both decks", modules, rb, new Vector3(2.7f, 0.25f, -0.12f), 11, 5.2f, -3, 2, 4);
        controller.Stabilizer = Surface("Horizontal stabilizer / elevator", modules, rb, new Vector3(0, 0.3f, -4.7f), 3.2f, 4, 0, 0, 12);
        controller.Fin = Surface("Vertical fin / rudder", modules, rb, new Vector3(0, 0.85f, -4.4f), 1.8f, 3.8f, 0, 0, 15);
        controller.Fin.transform.localRotation = Quaternion.Euler(0, 0, -90);
        var visual = plane.AddComponent<PlaneVisual>(); visual.Controller = controller;
        BuildAirplane(plane.transform, visual);
        var telemetry = plane.AddComponent<PlaneTelemetry>(); telemetry.Airframe = airframe; telemetry.Controller = controller;
        var hud = new GameObject("Flight instruments").AddComponent<PlaneHud>(); hud.Data = telemetry; hud.Controller = controller;
        var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera";
        camera.fieldOfView = 54; camera.farClipPlane = 4200; camera.nearClipPlane = 0.1f;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = ColorHex("B9D2D7");
        camera.transform.position = plane.transform.position + new Vector3(12, 6, -17);
        camera.transform.LookAt(plane.transform.position + Vector3.forward * 3);
        camera.gameObject.AddComponent<AudioListener>();
        camera.gameObject.AddComponent<PlaneCamera>().Follow = plane.transform;

        Time.fixedDeltaTime = 0.01f;
        var timeSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
        timeSettings.FindProperty("Fixed Timestep").floatValue = 0.01f; timeSettings.ApplyModifiedPropertiesWithoutUndo();
        PlayerSettings.productName = "Kukuruznik - Practice 3"; PlayerSettings.companyName = "PracticesUnity";
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.runInBackground = true;
        var tagSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        tagSettings.FindProperty("layers").GetArrayElementAtIndex(8).stringValue = "Ground"; tagSettings.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        EditorBuildSettings.RemoveConfigObject("com.unity.input.settings.actions");
        AssetDatabase.SaveAssets();
        if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(new Vector3(0, 1, 0), Quaternion.Euler(20, -32, 0), 17);
        Selection.activeGameObject = plane;
        File.WriteAllText("Documentation/scene-build.txt", ScenePath + "\n4 AeroSurface; 1 Rigidbody; 500 kg; input map Plane");
    }

    // Создаём четыре действия Value/Axis и сохраняем настоящий .inputactions для просмотра в Inspector.
    private static void CreateInput()
    {
        var input = ScriptableObject.CreateInstance<InputActionAsset>();
        var map = new InputActionMap("Plane"); input.AddActionMap(map);
        Axis(map, "Pitch", "<Keyboard>/w", "<Keyboard>/s", "<Gamepad>/leftStick/y", true);
        Axis(map, "Roll", "<Keyboard>/a", "<Keyboard>/d", "<Gamepad>/leftStick/x", false);
        Axis(map, "Yaw", "<Keyboard>/q", "<Keyboard>/e", "<Gamepad>/rightStick/x", false);
        Axis(map, "Throttle", "<Keyboard>/leftCtrl", "<Keyboard>/leftShift", null, false);
        File.WriteAllText(Root + "Input/Plane.inputactions", input.ToJson());
        UnityEngine.Object.DestroyImmediate(input);
        AssetDatabase.ImportAsset(Root + "Input/Plane.inputactions", ImportAssetOptions.ForceSynchronousImport);
    }

    // Ось клавиатуры строится из двух кнопок; у стика сохраняется аналоговое значение.
    private static void Axis(InputActionMap map, string name, string negative, string positive, string gamepad, bool invert)
    {
        var action = map.AddAction(name, InputActionType.Value);
        action.expectedControlType = "Axis";
        action.AddCompositeBinding("1DAxis").With("Negative", negative).With("Positive", positive);
        if (gamepad != null) action.AddBinding(gamepad, processors: invert ? "invert" : null);
    }

    // Создаём точку аэродинамического расчёта; видимые крылья остаются отдельной геометрией.
    private static AeroSurface Surface(string name, Transform parent, Rigidbody rb, Vector3 p, float area, float slope, float zero, float incidence, float control)
    {
        var surface = new GameObject(name).AddComponent<AeroSurface>(); surface.transform.SetParent(parent, false);
        surface.transform.localPosition = p; surface.Body = rb;
        surface.Area = area; surface.LiftSlope = slope; surface.ZeroLiftAngle = zero; surface.Incidence = incidence; surface.MaxDeflection = control;
        return surface;
    }

    // Собственная модель: профильные крылья, сужающийся фюзеляж, стойки, шасси и подвижные рули.
    private static void BuildAirplane(Transform parent, PlaneVisual visual)
    {
        Transform model = new GameObject("Visual / original biplane").transform; model.SetParent(parent, false);
        var fuselage = new GameObject("Tapered fuselage"); fuselage.transform.SetParent(model, false);
        var filter = fuselage.AddComponent<MeshFilter>(); filter.sharedMesh = FuselageMesh();
        fuselage.AddComponent<MeshRenderer>().sharedMaterial = cream;
        Sphere("Engine cowling", model, new Vector3(0, 0.05f, 2.2f), new Vector3(1.4f, 1.25f, 1), navy);
        Cylinder("Radial engine rim", model, new Vector3(0, 0.05f, 2.65f), new Vector3(1.05f, 0.12f, 1.05f), metal).localRotation = Quaternion.Euler(90, 0, 0);
        Sphere("Windscreen", model, new Vector3(0, 0.59f, 0.45f), new Vector3(0.92f, 0.58f, 1.15f), glass);
        Box("Cockpit roof", model, new Vector3(0, 0.92f, 0.13f), new Vector3(1, 0.075f, 1.15f), navy);
        for (int s = -1; s <= 1; s += 2)
        {
            Box("Cabin frame", model, new Vector3(s * 0.48f, 0.6f, 0.5f), new Vector3(0.045f, 0.6f, 0.055f), navy);
            for (int deck = 0; deck < 2; deck++)
            {
                float y = deck == 0 ? -0.34f : 1.13f;
                Wing("Fabric wing", model, new Vector3(s * 2.9f, y, -0.05f), 5.6f, 1.78f, amber);
                for (int rib = 0; rib < 9; rib++)
                    Box("Fabric rib", model, new Vector3(s * (0.65f + rib * 0.57f), y + 0.074f, -0.08f), new Vector3(0.018f, 0.012f, 1.5f), cream);
                Box("Wingtip stripe", model, new Vector3(s * 5.4f, y + 0.06f, -0.05f), new Vector3(0.4f, 0.02f, 1.62f), navy);
            }
            Brace("Interplane strut", model, new Vector3(s * 3.7f, -0.33f, 0.52f), new Vector3(s * 3.7f, 1.12f, 0.37f), 0.055f, navy);
            Brace("Interplane strut", model, new Vector3(s * 3.7f, -0.33f, -0.63f), new Vector3(s * 3.7f, 1.12f, -0.73f), 0.055f, navy);
            Brace("Bracing wire", model, new Vector3(s * 1.2f, -0.3f, 0.5f), new Vector3(s * 3.7f, 1.1f, -0.65f), 0.012f, metal);
            Brace("Cabane strut", model, new Vector3(s * 0.45f, 0.5f, 0.65f), new Vector3(s * 0.8f, 1.1f, 0.45f), 0.045f, navy);
            Brace("Landing gear", model, new Vector3(s * 0.5f, -0.3f, 0.5f), new Vector3(s * 1.1f, -0.71f, 0.75f), 0.065f, navy);
            if (s > 0) Label("03", model, new Vector3(0.35f, 0.07f, -2.35f), Quaternion.Euler(0, -90, 0), 0.14f, navy);
        }
        Wing("Tailplane", model, new Vector3(0, 0.3f, -4.55f), 3.4f, 1.1f, cream);
        var fin = Box("Tail fin", model, new Vector3(0, 0.93f, -4.45f), new Vector3(0.1f, 1.3f, 1.15f), amber);
        Box("Fin stripe", model, new Vector3(0, 1.1f, -4.45f), new Vector3(0.112f, 0.23f, 1.1f), navy);
        visual.Elevator = Pivot("Elevator pivot", model, new Vector3(0, 0.3f, -4.95f));
        Box("Elevator", visual.Elevator, new Vector3(0, 0, -0.19f), new Vector3(3.2f, 0.07f, 0.38f), amber);
        visual.Rudder = Pivot("Rudder pivot", model, new Vector3(0, 0.93f, -4.95f));
        Box("Rudder", visual.Rudder, new Vector3(0, 0, -0.18f), new Vector3(0.1f, 1.24f, 0.36f), red);
        visual.LeftAileron = Pivot("Left aileron pivot", model, new Vector3(-3.85f, -0.34f, -0.82f));
        visual.RightAileron = Pivot("Right aileron pivot", model, new Vector3(3.85f, -0.34f, -0.82f));
        Box("Left aileron", visual.LeftAileron, new Vector3(0, 0, -0.13f), new Vector3(2.65f, 0.07f, 0.26f), cream);
        Box("Right aileron", visual.RightAileron, new Vector3(0, 0, -0.13f), new Vector3(2.65f, 0.07f, 0.26f), cream);
        visual.Propeller = Pivot("Propeller shaft", model, new Vector3(0, 0.05f, 2.85f));
        Sphere("Spinner", visual.Propeller, new Vector3(0, 0, 0.11f), new Vector3(0.32f, 0.32f, 0.5f), red);
        Box("Propeller blade", visual.Propeller, Vector3.zero, new Vector3(0.18f, 2.3f, 0.09f), navy);
        Box("Blade tip", visual.Propeller, new Vector3(0, 1.03f, 0), new Vector3(0.19f, 0.24f, 0.095f), cream);
        Box("Blade tip", visual.Propeller, new Vector3(0, -1.03f, 0), new Vector3(0.19f, 0.24f, 0.095f), cream);
        visual.Wheels = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = i < 2 ? new Vector3(i == 0 ? -1.1f : 1.1f, -0.7f, 0.75f) : new Vector3(0, -0.88f, -4.25f);
            float radius = i < 2 ? 0.42f : 0.24f;
            var collision = new GameObject("Wheel collider"); collision.transform.SetParent(parent, false); collision.transform.localPosition = p;
            var sphere = collision.AddComponent<SphereCollider>(); sphere.radius = radius; sphere.sharedMaterial = groundFriction;
            var pivot = Pivot("Wheel visual", model, p); visual.Wheels[i] = pivot;
            Cylinder("Tyre", pivot, Vector3.zero, new Vector3(radius * 2, 0.13f, radius * 2), rubber).localRotation = Quaternion.Euler(0, 0, 90);
            Cylinder("Wheel hub", pivot, new Vector3(i == 0 ? -0.14f : 0.14f, 0, 0), new Vector3(radius * 0.85f, 0.025f, radius * 0.85f), metal).localRotation = Quaternion.Euler(0, 0, 90);
        }
    }

    // Замкнутый меш фюзеляжа из поперечных колец, вытянутый вдоль оси Z.
    private static Mesh FuselageMesh()
    {
        float[] z = { -5.05f, -4.2f, -2.2f, -0.5f, 1.25f, 2.2f };
        float[] width = { 0.07f, 0.18f, 0.33f, 0.55f, 0.59f, 0.51f };
        float[] height = { 0.09f, 0.22f, 0.4f, 0.6f, 0.62f, 0.52f };
        const int n = 12;
        var vertices = new Vector3[z.Length * n];
        var triangles = new System.Collections.Generic.List<int>();
        for (int j = 0; j < z.Length; j++)
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                vertices[j * n + i] = new Vector3(Mathf.Cos(a) * width[j], Mathf.Sin(a) * height[j], z[j]);
                if (j == z.Length - 1) continue;
                int a0 = j * n + i, a1 = j * n + (i + 1) % n, b0 = a0 + n, b1 = a1 + n;
                triangles.AddRange(new[] { a0, a1, b0, a1, b1, b0 });
            }
        for (int i = 1; i < n - 1; i++)
        {
            triangles.AddRange(new[] { 0, i + 1, i });
            int offset = (z.Length - 1) * n; triangles.AddRange(new[] { offset, offset + i, offset + i + 1 });
        }
        Mesh mesh = new Mesh { name = "Original biplane fuselage" }; mesh.vertices = vertices; mesh.triangles = triangles.ToArray(); mesh.RecalculateNormals();
        string path = Root + "Art/Fuselage.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path)) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path); return mesh;
    }

    // Крыло с тонким закруглённым сечением вместо толстого прямоугольного блока.
    private static void Wing(string name, Transform parent, Vector3 p, float span, float chord, Material mat)
    {
        Transform wing = Sphere(name, parent, p, new Vector3(span, 0.16f, chord), mat);
        wing.localRotation = Quaternion.Euler(-2, 0, 0);
    }
    private static Transform Pivot(string name, Transform parent, Vector3 p)
    { var o = new GameObject(name).transform; o.SetParent(parent, false); o.localPosition = p; return o; }
    private static Transform Box(string name, Transform parent, Vector3 p, Vector3 size, Material mat, bool solid = false) =>
        Primitive(PrimitiveType.Cube, name, parent, p, size, mat, solid);
    private static Transform Sphere(string name, Transform parent, Vector3 p, Vector3 size, Material mat) =>
        Primitive(PrimitiveType.Sphere, name, parent, p, size, mat, false);
    private static Transform Cylinder(string name, Transform parent, Vector3 p, Vector3 size, Material mat) =>
        Primitive(PrimitiveType.Cylinder, name, parent, p, size, mat, false);

    // Декоративные примитивы не имеют коллайдеров: физика остаётся на фюзеляже и колёсах.
    private static Transform Primitive(PrimitiveType type, string name, Transform parent, Vector3 p, Vector3 size, Material mat, bool solid)
    {
        GameObject o = GameObject.CreatePrimitive(type); o.name = name;
        o.transform.SetParent(parent, false); o.transform.localPosition = p; o.transform.localScale = size;
        o.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());
        return o.transform;
    }
    // Стойка между двумя точками, её длина и ориентация определяются автоматически.
    private static void Brace(string name, Transform parent, Vector3 a, Vector3 b, float radius, Material mat)
    {
        Transform t = Cylinder(name, parent, (a + b) * 0.5f, new Vector3(radius * 2, (b - a).magnitude * 0.5f, radius * 2), mat);
        t.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
    }
    private static void Label(string value, Transform parent, Vector3 p, Quaternion q, float size, Material unused)
    {
        var text = new GameObject(value).AddComponent<TextMesh>(); text.transform.SetParent(parent, false);
        text.transform.localPosition = p; text.transform.localRotation = q;
        text.text = value; text.fontSize = 64; text.characterSize = size; text.anchor = TextAnchor.MiddleCenter; text.color = ColorHex("183B50");
    }
    private static Color ColorHex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return c; }
    private static Material Mat(string name, string hex)
    {
        string path = Root + "Materials/" + name + ".mat"; Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
        mat.color = ColorHex(hex); mat.SetFloat("_Smoothness", name.Contains("Canopy") ? 0.65f : 0.22f);
        EditorUtility.SetDirty(mat); return mat;
    }
}
