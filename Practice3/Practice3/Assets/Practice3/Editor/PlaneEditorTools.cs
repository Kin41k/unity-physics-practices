using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SimulationCourse.Practice3;

// Меню запуска проверок и сборки. Локальный файл Temp используется только для команд этого проекта.
[InitializeOnLoad]
public static class PlaneEditorTools
{
    private static double next;
    // Восстанавливаем подписки после перекомпиляции и перехода в Play Mode.
    static PlaneEditorTools()
    {
        EditorApplication.update += Commands;
        EditorApplication.playModeStateChanged += mode =>
        {
            if (mode != PlayModeStateChange.EnteredPlayMode) return;
            string task = SessionState.GetString("Practice3.Task", "");
            SessionState.EraseString("Practice3.Task");
            if (task == "verify") new GameObject("Verification / temporary").AddComponent<PlaneProbe>();
            if (task == "record") new GameObject("Recording / temporary").AddComponent<PlaneRecording>();
        };
    }

    // Первый запуск из командной строки создаёт сцену и открывает Game View.
    public static void Setup()
    {
        PlaneSceneBuilder.Build(); GameView(); Verify();
    }

    [MenuItem("Practice 3/Run flight checks")]
    public static void Verify()
    {
        if (EditorApplication.isPlaying) { new GameObject("Verification / temporary").AddComponent<PlaneProbe>(); return; }
        EditorSceneManager.OpenScene(PlaneSceneBuilder.ScenePath);
        SessionState.SetString("Practice3.Task", "verify"); EditorApplication.isPlaying = true;
    }

    // Собираем только сцену третьей практики для Windows.
    [MenuItem("Practice 3/Build Windows player")]
    public static void BuildPlayer()
    {
        Directory.CreateDirectory("Build");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        { scenes = new[] { PlaneSceneBuilder.ScenePath }, locationPathName = "Build/Practice03.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
        File.WriteAllText("Documentation/player-build.txt", $"{report.summary.result}; errors={report.summary.totalErrors}; warnings={report.summary.totalWarnings}; bytes={report.summary.totalSize}");
    }

    // Записываем кадры демонстрации в Temp, чтобы затем собрать MP4 внешним видеокодером.
    [MenuItem("Practice 3/Record demonstration frames")]
    public static void Record()
    {
        if (EditorApplication.isPlaying) return;
        EditorSceneManager.OpenScene(PlaneSceneBuilder.ScenePath); GameView();
        SessionState.SetString("Practice3.Task", "record"); EditorApplication.isPlaying = true;
    }

    // Устанавливаем разрешение, при котором удобнее показывать приборы и записывать демонстрацию.
    [MenuItem("Practice 3/Game view 1280x720")]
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
            var item = Activator.CreateInstance(sizeType, new object[] { Enum.ToObject(modeType, 1), 1280, 720, "Practice 3" });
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
        string path = "Temp/practice3-action.txt"; if (!File.Exists(path)) return;
        string action = File.ReadAllText(path).Trim(); File.Delete(path);
        try
        {
            switch (action)
            {
                case "setup": Setup(); break;
                case "verify": Verify(); break;
                case "stop": EditorApplication.isPlaying = false; break;
                case "build": BuildPlayer(); break;
                case "refresh": AssetDatabase.Refresh(); break;
                case "clear":
                    typeof(Editor).Assembly.GetType("UnityEditor.LogEntries")?.GetMethod("Clear")?.Invoke(null, null);
                    break;
                case "record": Record(); break;
            }
        }
        catch (Exception e) { File.WriteAllText("Documentation/editor-error.txt", e.ToString()); Debug.LogException(e); }
    }
}
