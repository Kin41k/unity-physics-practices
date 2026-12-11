using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using SimulationCourse.Practice4;

// Оформление и геометрия дополнительного картодрома. Физика картинга здесь не меняется.
public static class KartCourseBuilder
{
    private static Transform root;
    private static Material road, white, pink, navy, cyan;
    private static PhysicsMaterial friction;

    // Маршрут: слалом → трамплин → две шпильки → широкая дуга → обратная прямая.
    public static void Build(Material asphalt, Material grass, Material light, Material rose, Material dark, Material aqua, PhysicsMaterial surface)
    {
        root = new GameObject("03 / Neon park - obstacle circuit").transform;
        road = asphalt; white = light; pink = rose; navy = dark; cyan = aqua; friction = surface;
        var path = new List<Vector3>();
        Line(path, new Vector3(230, 0, 0), new Vector3(230, 0, 150));
        Arc(path, 244, 150, 14, 180, 0);
        Line(path, new Vector3(258, 0, 150), new Vector3(258, 0, 70));
        Arc(path, 272, 70, 14, 180, 360);
        Line(path, new Vector3(286, 0, 70), new Vector3(286, 0, 200));
        Arc(path, 238, 200, 48, 0, 180);
        Line(path, new Vector3(190, 0, 200), new Vector3(190, 0, 0));
        Arc(path, 210, 0, 20, 180, 360);
        for (int i = path.Count - 1; i > 0; i--)
            if ((path[i] - path[i - 1]).sqrMagnitude < 0.001f) path.RemoveAt(i);
        RoadRibbon(path);
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 a = path[i], b = path[i + 1], d = b - a;
            if (d.sqrMagnitude < 0.001f) continue;
            Quaternion rotation = Quaternion.LookRotation(d);
            Vector3 right = Vector3.Cross(Vector3.up, d.normalized);
            for (int side = -1; side <= 1; side += 2)
            {
                B("Painted kerb", (a + b) / 2 + right * side * 8 + Vector3.up * 0.04f,
                    new Vector3(0.65f, 0.045f, d.magnitude + 0.15f), i % 2 == 0 ? white : (side < 0 ? cyan : pink)).rotation = rotation;
                if (i % 3 == 0)
                    B("Track edge reflector", (a + b) / 2 + right * side * 8.8f + Vector3.up * 0.3f,
                        new Vector3(0.18f, 0.6f, 0.18f), side < 0 ? cyan : pink);
            }
        }
        B("Access road from oval", new Vector3(162, 0.015f, 0), new Vector3(56, 0.02f, 12), road);
        Arrow(new Vector3(170, 0.06f, 0), 90, cyan);
        Gate("NEON PARK  /  04", 230, 10, pink);
        Gate("01  /  SLALOM", 230, 24, cyan);
        for (int i = 0; i < 3; i++)
        {
            float z = 38 + i * 18, side = i % 2 == 0 ? -1 : 1;
            // Блоки действительно сталкиваются с корпусом. Свободный проезд — 8 м.
            B("Slalom barrier " + i, new Vector3(230 + side * 4.1f, 0.48f, z), new Vector3(7.6f, 0.96f, 1.3f), i % 2 == 0 ? pink : cyan, true);
            for (int j = 0; j < 5; j++)
                B("Barrier white insert", new Vector3(230 + side * 4.1f - 3 + j * 1.5f, 0.54f, z - 0.665f), new Vector3(0.65f, 0.4f, 0.02f), white);
            Arrow(new Vector3(230 - side * 4, 0.06f, z - 6), 0, white);
        }
        Gate("02  /  AIR TIME", 230, 86, pink);
        Ramp("Launch ramp", 230, 94, 12, 12, 1.5f, true);
        Ramp("Landing ramp", 230, 110, 22, 14, 1.1f, false);
        for (int i = 0; i < 3; i++) Arrow(new Vector3(230, 0.07f, 80 + i * 4), 0, pink);
        Sign("03  /  HAIRPIN\nBRAKE + TAP SPACE", new Vector3(230, 2.8f, 142), 0, cyan);
        Sign("04  /  SWITCHBACK", new Vector3(258, 2.8f, 82), 180, pink);
        for (int i = 0; i < 5; i++)
        {
            Chevron(new Vector3(235 + i * 4, 0, 173), 0, 1);
            Chevron(new Vector3(264 + i * 4, 0, 47), 180, -1);
        }
        Arrow(new Vector3(258, 0.06f, 118), 180, pink);
        Arrow(new Vector3(286, 0.06f, 138), 0, cyan);
        Gate("05  /  FULL THROTTLE", 190, 110, cyan, 180);
        for (int i = 0; i < 12; i++)
            B("Starting grid", new Vector3(222.6f + i * 1.35f, 0.055f, 14), new Vector3(1.33f, 0.025f, 1.3f), i % 2 == 0 ? white : navy);
        // Сценография расположена на островках вне траектории движения.
        for (int i = 0; i < 7; i++)
        {
            Tree(207, 32 + i * 23, i);
            Tree(306, 65 + i * 23, i + 1);
        }
        for (int step = 0; step < 4; step++)
        {
            B("Grandstand step", new Vector3(169 - step * 2.3f, 0.6f + step * 0.65f, 55), new Vector3(2.4f, 1.2f + step * 1.3f, 33), navy);
            for (int seat = 0; seat < 12; seat++)
                B("Grandstand seat", new Vector3(169 - step * 2.3f, 1.28f + step * 1.3f, 40 + seat * 2.6f), new Vector3(1.3f, 0.22f, 1.8f), (step + seat) % 3 == 0 ? pink : cyan);
        }
        B("Grandstand canopy", new Vector3(164.5f, 8, 55), new Vector3(13, 0.35f, 37), white);
        foreach (float z in new[] { 38f, 72f }) B("Canopy post", new Vector3(159, 4, z), new Vector3(0.35f, 8, 0.35f), navy);
        Sign("KART LAB\nNEON PARK", new Vector3(210, 3.8f, -23), 180, pink);
        var course = root.gameObject.AddComponent<KartCourse>(); course.Route = path.ToArray();
    }

    // Точки прямых/дуг нужны и генератору, и мини-карте в игре.
    private static void Line(List<Vector3> p, Vector3 a, Vector3 b)
    {
        int n = Mathf.CeilToInt(Vector3.Distance(a, b) / 3);
        for (int i = 0; i <= n; i++) p.Add(Vector3.Lerp(a, b, i / (float)n));
    }
    private static void Arc(List<Vector3> p, float x, float z, float r, float from, float to)
    {
        int n = Mathf.CeilToInt(Mathf.Abs(to - from) * Mathf.Deg2Rad * r / 2);
        for (int i = 1; i <= n; i++)
        { float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad; p.Add(new Vector3(x + Mathf.Cos(a) * r, 0, z + Mathf.Sin(a) * r)); }
    }

    // Статическая сетка с плавным въездом. Треугольный коллайдер совпадает с видимой поверхностью.
    private static void Ramp(string name, float x, float z, float length, float width, float height, bool launch)
    {
        const int steps = 32;
        int bottom = (steps + 1) * 2;
        var v = new Vector3[bottom * 2]; var triangles = new List<int>();
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float y = launch ? height * t * t - 0.04f * (1 - t) : height * (1 - t) * (1 - t) - 0.04f * t;
            // Край заглублён в землю: низкий корпус встречает наклон, а не ребро сетки.
            v[i * 2] = new Vector3(-width / 2, y, t * length);
            v[i * 2 + 1] = new Vector3(width / 2, y, t * length);
            v[bottom + i * 2] = new Vector3(-width / 2, -0.2f, t * length);
            v[bottom + i * 2 + 1] = new Vector3(width / 2, -0.2f, t * length);
            if (i == steps) continue;
            int k = i * 2;
            triangles.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3,
                k, bottom + k, k + 2, k + 2, bottom + k, bottom + k + 2,
                k + 1, k + 3, bottom + k + 1, k + 3, bottom + k + 3, bottom + k + 1,
                bottom + k, bottom + k + 1, bottom + k + 2, bottom + k + 1, bottom + k + 3, bottom + k + 2 });
        }
        triangles.AddRange(new[] { 0, 1, bottom, 1, bottom + 1, bottom,
            bottom - 2, bottom * 2 - 2, bottom - 1, bottom - 1, bottom * 2 - 2, bottom * 2 - 1 });
        var mesh = new Mesh { name = name, vertices = v, triangles = triangles.ToArray() }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string asset = "Assets/Practice4/Art/" + name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(asset);
        if (old) { EditorUtility.CopySerialized(mesh, old); Object.DestroyImmediate(mesh); mesh = old; } else AssetDatabase.CreateAsset(mesh, asset);
        var o = new GameObject(name); o.transform.SetParent(root); o.transform.position = new Vector3(x, 0, z); o.layer = 8;
        o.AddComponent<MeshFilter>().sharedMesh = mesh;
        o.AddComponent<MeshRenderer>().sharedMaterial = launch ? pink : cyan;
        var collider = o.AddComponent<MeshCollider>(); collider.sharedMesh = mesh; collider.sharedMaterial = friction;
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 12; i++)
            {
                float t = (i + 0.5f) / 12;
                float y = launch ? height * t * t - 0.04f * (1 - t) : height * (1 - t) * (1 - t) - 0.04f * t;
                B("Ramp edge", new Vector3(x + side * (width / 2 + 0.2f), y + 0.18f, z + t * length), new Vector3(0.25f, 0.35f, length / 12), i % 2 == 0 ? white : navy);
            }
    }

    // Единая лента без перекрывающихся плоскостей: на шпильках нет мерцания и радиальных швов.
    private static void RoadRibbon(List<Vector3> path)
    {
        int n = path.Count; var vertices = new Vector3[n * 2]; var triangles = new int[(n - 1) * 6];
        for (int i = 0; i < n; i++)
        {
            Vector3 tangent = path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(0, i - 1)];
            if (i == 0 || i == n - 1) tangent = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, tangent.normalized);
            vertices[i * 2] = path[i] - right * 8 + Vector3.up * 0.035f;
            vertices[i * 2 + 1] = path[i] + right * 8 + Vector3.up * 0.035f;
            if (i == n - 1) continue;
            int j = i * 6, k = i * 2;
            triangles[j] = k; triangles[j + 1] = k + 2; triangles[j + 2] = k + 1;
            triangles[j + 3] = k + 1; triangles[j + 4] = k + 2; triangles[j + 5] = k + 3;
        }
        var mesh = new Mesh { name = "Neon Park road ribbon", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        const string asset = "Assets/Practice4/Art/Neon Park road.asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(asset);
        if (old) { EditorUtility.CopySerialized(mesh, old); Object.DestroyImmediate(mesh); mesh = old; } else AssetDatabase.CreateAsset(mesh, asset);
        var o = new GameObject("Continuous circuit surface"); o.transform.SetParent(root, false);
        o.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = o.AddComponent<MeshRenderer>(); renderer.sharedMaterial = road; renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private static void Gate(string label, float x, float z, Material accent, float yaw = 0)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            B("Gate footing", new Vector3(x + side * 9.5f, 0.25f, z), new Vector3(1.6f, 0.5f, 1.6f), navy);
            B("Gate upright", new Vector3(x + side * 9.5f, 2.8f, z), new Vector3(0.45f, 5.6f, 0.6f), accent);
        }
        B("Gate header", new Vector3(x, 5.5f, z), new Vector3(19.5f, 1.15f, 0.65f), navy);
        B("Gate luminous stripe", new Vector3(x, 6.1f, z), new Vector3(19.5f, 0.16f, 0.7f), accent);
        Label(label, new Vector3(x, 5.5f, z + (yaw == 0 ? -0.34f : 0.34f)), yaw, 0.25f, white.color);
    }
    private static void Sign(string label, Vector3 p, float yaw, Material accent)
    {
        B("Sign panel", p, new Vector3(12, 2.2f, 0.22f), navy);
        B("Sign accent", p + Vector3.up * 1.15f, new Vector3(12, 0.14f, 0.25f), accent);
        Label(label, p + (yaw == 0 ? Vector3.back : Vector3.forward) * 0.13f, yaw, 0.22f, white.color);
    }
    private static void Chevron(Vector3 p, float yaw, int direction)
    {
        B("Hairpin chevron panel", p + Vector3.up * 1.3f, new Vector3(3.2f, 2, 0.2f), navy, true);
        Label(direction > 0 ? ">>" : "<<", p + new Vector3(0, 1.3f, yaw == 0 ? -0.11f : 0.11f), yaw, 0.55f, pink.color);
    }
    private static void Arrow(Vector3 p, float yaw, Material mat)
    {
        Quaternion q = Quaternion.Euler(0, yaw, 0);
        B("Direction arrow stem", p, new Vector3(0.3f, 0.015f, 2.5f), mat).rotation = q;
        for (int side = -1; side <= 1; side += 2)
            B("Direction arrow tip", p + q * new Vector3(side * 0.5f, 0, 0.65f), new Vector3(0.28f, 0.015f, 1.5f), mat).rotation = q * Quaternion.Euler(0, side * 45, 0);
    }
    private static void Tree(float x, float z, int variant)
    {
        B("Tree trunk", new Vector3(x, 1.2f, z), new Vector3(0.5f, 2.4f, 0.5f), navy);
        var top = B("Geometric tree crown", new Vector3(x, 3.3f, z), new Vector3(3, 3.5f, 3), variant % 3 == 0 ? pink : cyan);
        top.rotation = Quaternion.Euler(0, variant * 23, 0);
        B("Planter", new Vector3(x, 0.2f, z), new Vector3(3.6f, 0.4f, 3.6f), white);
    }
    // Коллайдеры оставляем только у настоящих препятствий; рампы имеют отдельную дорожную сетку.
    private static Transform B(string name, Vector3 p, Vector3 size, Material mat, bool solid = false)
    {
        var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.name = name; o.transform.SetParent(root, false);
        o.transform.position = p; o.transform.localScale = size; o.GetComponent<Renderer>().sharedMaterial = mat;
        if (size.y < 0.1f) o.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        if (!solid) Object.DestroyImmediate(o.GetComponent<Collider>()); else o.GetComponent<Collider>().sharedMaterial = friction;
        return o.transform;
    }
    private static void Label(string value, Vector3 p, float yaw, float size, Color color)
    {
        var t = new GameObject(value).AddComponent<TextMesh>(); t.transform.SetParent(root); t.transform.position = p;
        t.transform.rotation = Quaternion.Euler(0, yaw, 0); t.text = value; t.fontSize = 64;
        t.characterSize = size * 0.45f; t.anchor = TextAnchor.MiddleCenter; t.color = color;
    }
}
