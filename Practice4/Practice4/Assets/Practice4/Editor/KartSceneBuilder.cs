using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using SimulationCourse.Practice4;

// Создаёт самостоятельную сцену; повторный запуск перезаписывает её расстановку.
public static class KartSceneBuilder
{
    public const string ScenePath = "Assets/Scenes/Practice 4.unity";
    private const string Root = "Assets/Practice4/";
    private static Material asphalt, grass, white, pink, navy, cyan;

    [MenuItem("Practice 4/Create kart scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Root + "Materials");
        Directory.CreateDirectory("Documentation");
        CreateInput();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        asphalt = Mat("Asphalt", "303F4B"); grass = Mat("Grass", "829B85"); white = Mat("White", "EEEBDD");
        pink = Mat("Racing pink", "E77493"); navy = Mat("Graphite", "142D3B"); cyan = Mat("Cyan", "6ACDCE");
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Hex("C9E1E9");
        RenderSettings.ambientEquatorColor = Hex("B7C7CA"); RenderSettings.ambientGroundColor = Hex("718278");
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("BCD6DD"); RenderSettings.fogStartDistance = 250; RenderSettings.fogEndDistance = 800;
        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional;
        sun.intensity = 1.7f; sun.color = Hex("FFF3DD"); sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(43, -30, 0);
        var friction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Root + "Materials/Frictionless.asset");
        if (!friction)
        {
            friction = new PhysicsMaterial("Frictionless chassis / track");
            AssetDatabase.CreateAsset(friction, Root + "Materials/Frictionless.asset");
        }
        friction.staticFriction = friction.dynamicFriction = friction.bounciness = 0;
        friction.frictionCombine = PhysicsMaterialCombine.Minimum; EditorUtility.SetDirty(friction);
        Transform env = new GameObject("01 / Kart laboratory").transform;
        Transform ground = Box("Ground", env, new Vector3(30, -0.5f, 260), new Vector3(1800, 1, 1800), grass, true);
        ground.gameObject.layer = 8; ground.GetComponent<Collider>().sharedMaterial = friction;
        Box("Handling pad", env, new Vector3(0, 0.006f, 180), new Vector3(110, 0.012f, 570), asphalt);
        for (int i = 0; i < 35; i++)
        {
            float z = -60 + i * 15;
            Box("Acceleration lane dash", env, new Vector3(0, 0.02f, z), new Vector3(0.13f, 0.012f, 5), white);
            if (i % 5 == 0) Text(i * 15 + " m", env, new Vector3(-12, 0.025f, z), Quaternion.Euler(90, 0, 0), 0.4f, white.color);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Box("Lane edge", env, new Vector3(side * 10, 0.021f, 180), new Vector3(0.16f, 0.01f, 565), cyan);
            for (int i = 0; i < 37; i++)
            {
                Box("Pad boundary", env, new Vector3(side * 53, 0.14f, -80 + i * 15), new Vector3(0.25f, 0.28f, 6), i % 2 == 0 ? white : pink);
            }
        }
        // Овальная трасса рядом с площадкой. Сегменты строятся по касательной к маршруту.
        var points = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i <= 30; i++) points.Add(new Vector3(70, 0.018f, i * 6));
        for (int i = 1; i <= 48; i++)
        {
            float a = Mathf.PI - i * Mathf.PI / 48;
            points.Add(new Vector3(105 + 35 * Mathf.Cos(a), 0.018f, 180 + 35 * Mathf.Sin(a)));
        }
        for (int i = 1; i <= 30; i++) points.Add(new Vector3(140, 0.018f, 180 - i * 6));
        for (int i = 1; i <= 48; i++)
        {
            float a = -i * Mathf.PI / 48;
            points.Add(new Vector3(105 + 35 * Mathf.Cos(a), 0.018f, 35 * Mathf.Sin(a)));
        }
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 a = points[i], b = points[(i + 1) % points.Count], d = b - a;
            var road = Box("Circuit surface", env, (a + b) / 2, new Vector3(12, 0.02f, d.magnitude + 0.16f), asphalt);
            road.rotation = Quaternion.LookRotation(d);
            Vector3 right = Vector3.Cross(Vector3.up, d.normalized);
            if (i % 2 == 0)
                for (int side = -1; side <= 1; side += 2)
                {
                    var curb = Box("Circuit kerb", env, (a + b) / 2 + right * side * 6.05f + Vector3.up * 0.045f,
                        new Vector3(0.65f, 0.08f, d.magnitude + 0.1f), i % 4 == 0 ? pink : white);
                    curb.rotation = Quaternion.LookRotation(d);
                }
        }
        Box("Circuit entry", env, new Vector3(41, 0.02f, 20), new Vector3(72, 0.025f, 13), asphalt);
        for (int row = 0; row < 2; row++)
            for (int col = 0; col < 12; col++)
                Box("Start checker", env, new Vector3(-8.25f + col * 1.5f, 0.035f, 7 + row * 1.5f),
                    new Vector3(1.48f, 0.012f, 1.48f), (row + col) % 2 == 0 ? white : navy);
        // Паддок и барьеры остаются вне коридора числовых испытаний.
        Transform decor = new GameObject("02 / Paddock").transform;
        for (int i = 0; i < 5; i++)
        {
            float z = -28 + i * 14;
            Box("Garage", decor, new Vector3(-33, 2.8f, z), new Vector3(12, 5.6f, 11), white);
            Box("Garage roof", decor, new Vector3(-33, 5.7f, z), new Vector3(13, 0.3f, 12), navy);
            Box("Garage door", decor, new Vector3(-26.94f, 1.8f, z), new Vector3(0.08f, 3.5f, 7), navy);
            Box("Garage accent", decor, new Vector3(-26.88f, 4.1f, z), new Vector3(0.1f, 0.28f, 10), i % 2 == 0 ? pink : cyan);
        }
        Text("KART LAB / 04", decor, new Vector3(-26.7f, 4.65f, 0), Quaternion.Euler(0, -90, 0), 0.19f, navy.color);
        KartCourseBuilder.Build(asphalt, grass, white, pink, navy, cyan, friction);
        var kartObject = new GameObject("Kart / 220 kg");
        kartObject.transform.position = new Vector3(230, 0.215f, 0);
        var body = kartObject.AddComponent<Rigidbody>(); body.mass = 220;
        var collider = kartObject.AddComponent<BoxCollider>(); collider.size = new Vector3(1.05f, 0.4f, 1.7f); collider.sharedMaterial = friction;
        var config = AssetDatabase.LoadAssetAtPath<KartConfig>(Root + "KartConfig.asset");
        if (!config) { config = ScriptableObject.CreateInstance<KartConfig>(); AssetDatabase.CreateAsset(config, Root + "KartConfig.asset"); }
        var kart = kartObject.AddComponent<KartController>(); kart.ConfigAsset = config; kart.Body = body;
        kart.Actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "Input/Kart.inputactions");
        kart.Engine = kartObject.AddComponent<KartEngine>();
        var presentation = kartObject.AddComponent<KartPresentation>(); presentation.Kart = kart;
        AddModel(kart, presentation);
        var hud = new GameObject("Kart HUD").AddComponent<KartHud>(); hud.Kart = kart;
        var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera";
        camera.fieldOfView = 54; camera.farClipPlane = 1100; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Hex("BCD6DD");
        camera.transform.position = kartObject.transform.position + new Vector3(3.2f, 3, -5.7f);
        camera.transform.LookAt(kartObject.transform.position + Vector3.forward * 2);
        camera.gameObject.AddComponent<AudioListener>(); presentation.FollowCamera = camera.transform;
        PlayerSettings.productName = "Kart Lab - Practice 4"; PlayerSettings.companyName = "PracticesUnity";
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.runInBackground = true;
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets(); Selection.activeGameObject = kartObject;
        if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(new Vector3(0, 1, 10), Quaternion.Euler(24, -25, 0), 25);
        File.WriteAllText("Documentation/scene-build.txt", ScenePath + "\nKenney Car Kit 3.1; 4 tyre points; 1 Rigidbody");
    }

    // В ассете Kenney колёса отдельные. Переносим их под два узла: руль и качение.
    private static void AddModel(KartController kart, KartPresentation presentation)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/kart-oodi.fbx");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(source, kart.transform);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Visual / Kenney kart-oodi";
        var renderers = model.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        float factor = 2.25f / bounds.size.z;
        model.transform.localScale *= factor;
        model.transform.localPosition -= new Vector3(bounds.center.x - kart.transform.position.x,
            bounds.min.y - kart.transform.position.y, bounds.center.z - kart.transform.position.z) * factor;
        model.transform.localPosition += Vector3.down * 0.2f;
        Material palette = Mat("Kenney palette", "FFFFFF");
        palette.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/colormap.png"));
        foreach (var r in renderers) r.sharedMaterial = palette;
        var nodes = model.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("wheel-", StringComparison.OrdinalIgnoreCase)).ToArray();
        File.WriteAllText("Documentation/model-nodes.txt", string.Join("\n", nodes.Select(t => t.name)));
        if (nodes.Length != 4) throw new InvalidOperationException("Expected 4 wheel nodes in Kenney model.");
        nodes = nodes.OrderByDescending(t => t.position.z).Take(2).OrderBy(t => t.position.x)
            .Concat(nodes.OrderBy(t => t.position.z).Take(2).OrderBy(t => t.position.x)).ToArray();
        kart.Wheels = new KartWheel[4]; presentation.WheelSteering = new Transform[4]; presentation.WheelRolling = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var r = nodes[i].GetComponentInChildren<Renderer>();
            Vector3 center = r.bounds.center;
            Transform steering = new GameObject((i < 2 ? "Front " : "Rear ") + (i % 2 == 0 ? "left" : "right") + " steering").transform;
            steering.SetParent(kart.transform, false); steering.position = center;
            Transform rolling = new GameObject("Rolling pivot").transform; rolling.SetParent(steering, false);
            nodes[i].SetParent(rolling, true);
            presentation.WheelSteering[i] = steering; presentation.WheelRolling[i] = rolling;
            var wheel = new GameObject("Tyre force point " + i).AddComponent<KartWheel>(); wheel.transform.SetParent(kart.transform, false);
            wheel.LocalPoint = kart.transform.InverseTransformPoint(center); wheel.LocalPoint.y = -0.2f;
            wheel.transform.localPosition = wheel.LocalPoint; wheel.Front = i < 2; kart.Wheels[i] = wheel;
        }
    }

    // Move — Vector2 из WASD/стика; ручник — отдельная кнопка.
    private static void CreateInput()
    {
        var input = ScriptableObject.CreateInstance<InputActionAsset>(); var map = new InputActionMap("Kart"); input.AddActionMap(map);
        var move = map.AddAction("Move", InputActionType.Value); move.expectedControlType = "Vector2";
        move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        move.AddBinding("<Gamepad>/leftStick");
        var handbrake = map.AddAction("Handbrake", InputActionType.Button); handbrake.AddBinding("<Keyboard>/space"); handbrake.AddBinding("<Gamepad>/buttonSouth");
        File.WriteAllText(Root + "Input/Kart.inputactions", input.ToJson()); UnityEngine.Object.DestroyImmediate(input);
        AssetDatabase.ImportAsset(Root + "Input/Kart.inputactions", ImportAssetOptions.ForceSynchronousImport);
    }
    // Прямоугольная деталь старой площадки. Полоса препятствий строится отдельно.
    private static Transform Box(string name, Transform parent, Vector3 p, Vector3 size, Material mat, bool solid = false)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.name = name;
        o.transform.SetParent(parent, false); o.transform.localPosition = p; o.transform.localScale = size;
        var renderer = o.GetComponent<Renderer>(); renderer.sharedMaterial = mat;
        // Тонкая разметка и дорожные плоскости не отбрасывают тени на соседние плоскости.
        if (size.y < 0.1f) renderer.shadowCastingMode = ShadowCastingMode.Off;
        if (!solid) UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>()); return o.transform;
    }
    private static void Text(string value, Transform parent, Vector3 p, Quaternion q, float size, Color color)
    {
        var text = new GameObject(value).AddComponent<TextMesh>(); text.transform.SetParent(parent, false);
        text.transform.localPosition = p; text.transform.localRotation = q; text.text = value;
        text.fontSize = 64; text.characterSize = size; text.anchor = TextAnchor.MiddleCenter; text.color = color;
    }
    private static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return c; }
    private static Material Mat(string name, string color)
    {
        string path = Root + "Materials/" + name + ".mat"; Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
        mat.color = Hex(color); mat.SetFloat("_Smoothness", 0.2f); EditorUtility.SetDirty(mat); return mat;
    }
}
