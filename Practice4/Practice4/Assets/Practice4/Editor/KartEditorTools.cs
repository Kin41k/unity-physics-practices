using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SimulationCourse.Practice4;

// Меню запуска проверок и сборки. Локальный файл Temp используется только для команд этого проекта.
[InitializeOnLoad]
public static class KartEditorTools
{
    private static double next;
    // Восстанавливаем подписки после перекомпиляции и перехода в Play Mode.
    static KartEditorTools()
    {
        EditorApplication.update += Commands;
        EditorApplication.playModeStateChanged += mode =>
        {
            if (mode != PlayModeStateChange.EnteredPlayMode) return;
            string task = SessionState.GetString("Practice4.Task", "");
            SessionState.EraseString("Practice4.Task");
            if (task == "verify") new GameObject("Verification / temporary").AddComponent<KartProbe>();
            if (task == "record") new GameObject("Recording / temporary").AddComponent<KartRecording>();
            if (task == "preview") new GameObject("Demo driver / temporary").AddComponent<KartRecording>().CaptureFrames = false;
            if (task == "course") new GameObject("Course checks / temporary").AddComponent<KartCourseProbe>();
        };
    }

    // Первый запуск из командной строки создаёт сцену и открывает Game View.
    public static void Setup()
    {
        KartSceneBuilder.Build(); GameView(); Verify();
    }

    // Открывает сохранённую сцену после перезапуска компьютера, без пересоздания.
    public static void OpenScene()
    {
        EditorSceneManager.OpenScene(KartSceneBuilder.ScenePath); GameView();
    }

    [MenuItem("Practice 4/Run obstacle course checks")]
    public static void CourseChecks()
    {
        if (EditorApplication.isPlaying) return;
        EditorSceneManager.OpenScene(KartSceneBuilder.ScenePath); GameView();
        SessionState.SetString("Practice4.Task", "course"); EditorApplication.isPlaying = true;
    }

    [MenuItem("Practice 4/Run driving checks")]
    public static void Verify()
    {
        if (EditorApplication.isPlaying) { new GameObject("Verification / temporary").AddComponent<KartProbe>(); return; }
        EditorSceneManager.OpenScene(KartSceneBuilder.ScenePath);
        SessionState.SetString("Practice4.Task", "verify"); EditorApplication.isPlaying = true;
    }

    // Собираем только сцену четвёртой практики для Windows.
    [MenuItem("Practice 4/Build Windows player")]
    public static void BuildPlayer()
    {
        Directory.CreateDirectory("Build");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        { scenes = new[] { KartSceneBuilder.ScenePath }, locationPathName = "Build/Practice04.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
        File.WriteAllText("Documentation/player-build.txt", $"{report.summary.result}; errors={report.summary.totalErrors}; warnings={report.summary.totalWarnings}; bytes={report.summary.totalSize}");
    }

    // Записываем кадры демонстрации в Temp, чтобы затем собрать MP4 внешним видеокодером.
    [MenuItem("Practice 4/Record demonstration frames")]
    public static void Record()
    {
        if (EditorApplication.isPlaying) return;
        EditorSceneManager.OpenScene(KartSceneBuilder.ScenePath); GameView();
        SessionState.SetString("Practice4.Task", "record"); EditorApplication.isPlaying = true;
    }

    // Устанавливаем разрешение, при котором удобнее показывать приборы и записывать демонстрацию.
    [MenuItem("Practice 4/Game view 1280x720")]
    public static void GameView()
    {
        var assembly = typeof(Editor).Assembly;
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizeType = assembly.GetType("UnityEditor.GameViewSize");
        var modeType = assembly.GetType("UnityEditor.GameViewSizeType");
        var sizes = singleton.GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { 0 });
        int count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null), index = -1;
        for (int i = 0; i < count; i++)
        {
            var item = group.GetType().GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
            if ((int)sizeType.GetProperty("width").GetValue(item) == 1280 && (int)sizeType.GetProperty("height").GetValue(item) == 720) { index = i; break; }
        }
        if (index < 0)
        {
            var item = Activator.CreateInstance(sizeType, new object[] { Enum.ToObject(modeType, 1), 1280, 720, "Practice 4" });
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { item }); index = count;
        }
        var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
        view.GetType().GetProperty("selectedSizeIndex").SetValue(view, index); view.Focus();
    }

    // Ограниченный набор локальных команд упрощает работу с открытым редактором.
    private static void Commands()
    {
        if (EditorApplication.timeSinceStartup < next || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        next = EditorApplication.timeSinceStartup + 0.5;
        string path = "Temp/practice4-action.txt"; if (!File.Exists(path)) return;
        string action = File.ReadAllText(path).Trim(); File.Delete(path);
        try
        {
            switch (action)
            {
                case "setup": Setup(); break;
                case "layout": KartSceneBuilder.Build(); GameView(); break;
                case "verify": Verify(); break;
                case "stop": EditorApplication.isPlaying = false; break;
                case "build": BuildPlayer(); break;
                case "refresh": AssetDatabase.Refresh(); break;
                case "clear":
                    typeof(Editor).Assembly.GetType("UnityEditor.LogEntries")?.GetMethod("Clear")?.Invoke(null, null);
                    break;
                case "record": Record(); break;
                case "preview":
                    EditorSceneManager.OpenScene(KartSceneBuilder.ScenePath); GameView();
                    SessionState.SetString("Practice4.Task", "preview"); EditorApplication.isPlaying = true;
                    break;
                case "course": CourseChecks(); break;
                case "overview": KartCourseProbe.Overview(); break;
                case "inspect":
                    File.WriteAllText("Temp/scene-inspection.txt", string.Join("\n",
                        UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                        .Select(r => $"{r.name}: pos={r.transform.position}; bounds={r.bounds}; material={r.sharedMaterial?.name}; color={r.sharedMaterial?.color}")));
                    break;
            }
        }
        catch (Exception e) { File.WriteAllText("Documentation/editor-error.txt", e.ToString()); Debug.LogException(e); }
    }
}
