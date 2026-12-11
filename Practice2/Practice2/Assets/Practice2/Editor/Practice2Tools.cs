using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SimulationCourse.Practice2;

// Служебные команды меню Unity для проверки сцены, сборки и настройки окна Game.
[InitializeOnLoad]
public static class Practice2Tools
{
    private const string ProbePending = "Practice2.ProbePending";

    // После загрузки редактора подписываемся на смену Play Mode, чтобы запускать отложенную проверку.
    static Practice2Tools() => EditorApplication.playModeStateChanged += OnMode;

    // Открываем сцену практики и запускаем проверки; если игра уже идёт, добавляем проверку сразу.
    [MenuItem("Practice 2/Run flight checks")]
    public static void Verify()
    {
        if (EditorApplication.isPlaying)
        {
            new GameObject("Verification (temporary)").AddComponent<Practice2Probe>();
            return;
        }
        if (EditorSceneManager.GetActiveScene().path != Practice2Scene.ScenePath)
            EditorSceneManager.OpenScene(Practice2Scene.ScenePath);
        SessionState.SetBool(ProbePending, true);
        EditorApplication.isPlaying = true;
    }

    // Дожидаемся запуска Play Mode и создаём проверяющий компонент ровно один раз по запросу.
    private static void OnMode(PlayModeStateChange mode)
    {
        if (mode != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(ProbePending, false)) return;
        SessionState.SetBool(ProbePending, false);
        new GameObject("Verification (temporary)").AddComponent<Practice2Probe>();
    }

    // Собираем Windows x64, записываем итог сборки и копируем сведения об авторе модели.
    [MenuItem("Practice 2/Build Windows player")]
    public static void BuildPlayer()
    {
        Directory.CreateDirectory("Build");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Practice2Scene.ScenePath },
            locationPathName = "Build/Practice02.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        File.WriteAllText("Documentation/player-build.txt",
            $"{report.summary.result}; errors={report.summary.totalErrors}; warnings={report.summary.totalWarnings}; bytes={report.summary.totalSize}");
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            File.Copy("Assets/Practice2/Art/NOTICE.txt", "Build/NOTICE.txt", true);
    }

    // Выбираем или создаём размер Game 1280×720 через внутренний API редактора.
    [MenuItem("Practice 2/Game view 1280x720")]
    public static void GameView()
    {
        var assembly = typeof(Editor).Assembly;
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var size = assembly.GetType("UnityEditor.GameViewSize");
        var mode = assembly.GetType("UnityEditor.GameViewSizeType");
        var sizes = singleton.GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { 0 });
        int count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
        int index = -1;
        var get = group.GetType().GetMethod("GetGameViewSize");
        for (int i = 0; i < count; i++)
        {
            object item = get.Invoke(group, new object[] { i });
            if (item != null && (int)size.GetProperty("width").GetValue(item) == 1280
                && (int)size.GetProperty("height").GetValue(item) == 720) { index = i; break; }
        }
        if (index < 0)
        {
            var entry = Activator.CreateInstance(size, new object[] { Enum.ToObject(mode, 1), 1280, 720, "Practice 2" });
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { entry });
            index = count;
        }
        var view = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
        view.GetType().GetProperty("selectedSizeIndex").SetValue(view, index);
        view.Focus();
    }
}
