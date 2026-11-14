#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

// Mid 제출 영상: Unity Recorder(Movie, MP4)로 메인 씬을 편집 없이 처음부터 끝까지 녹화합니다.
// 메뉴: Tools/Mid/Record Submission Video  또는  -executeMethod MidRecorder.RecordFromCommandLine
public static class MidRecorder
{
    const string ScenePath = "Assets/Mid/Mid.unity";
    const string Flag = "MidRecorder.Active";
    const string QuitFlag = "MidRecorder.Quit";
    const int Fps = 30;
    const int Frames = 960; // 28 s sequence / 0.9 playback speed ≈ 31.1 s, + short tail = 32 s
    static RecorderController controller;
    static int startedFrame = -1;

    [MenuItem("Tools/Mid/Record Submission Video")]
    public static void RecordFromMenu() { Begin(false); }

    public static void RecordFromCommandLine() { Begin(true); }

    static void Begin(bool quit)
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(Flag, true);
        SessionState.SetBool(QuitFlag, quit);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += Tick;
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Flag, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings"));
            Directory.CreateDirectory(dir);
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Mid_202202842";
            movie.Enabled = true;
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            movie.OutputFile = Path.Combine(dir, "Mid_202202842_황승경").Replace('\\', '/');
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToFrameInterval(0, Frames - 1);
            settings.FrameRate = Fps;
            settings.CapFrameRate = true;
            controller = new RecorderController(settings);
            controller.PrepareRecording();
            controller.StartRecording();
            startedFrame = Time.frameCount;
            Debug.Log("[MidRecorder] recording started -> " + movie.OutputFile);
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Flag, false);
            if (SessionState.GetBool(QuitFlag, false))
            {
                Debug.Log("[MidRecorder] done, quitting");
                EditorApplication.Exit(0);
            }
        }
    }

    static void Tick()
    {
        if (controller == null || !EditorApplication.isPlaying) return;
        if (!controller.IsRecording() && Time.frameCount > startedFrame + 5)
        {
            Debug.Log("[MidRecorder] recording finished");
            controller = null;
            EditorApplication.ExitPlaymode();
        }
    }
}
#endif
