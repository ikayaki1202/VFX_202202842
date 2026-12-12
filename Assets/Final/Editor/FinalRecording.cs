using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEngine;

public static class FinalRecording
{
    const string active=FinalRehearsal.Active;
    static RecorderController controller;
    static int startingFrame;
    static double start;
    public static void Probe(){
        EditorSceneManager.OpenScene(FinalStudio.Scene);
        SessionState.SetBool(FinalRehearsal.Controls,true);
        EditorApplication.delayCall+=()=>EditorApplication.delayCall+=()=>EditorApplication.EnterPlaymode();
    }
    public static void Trial()=>Begin(true,true);
    public static void BakePreview(){FinalDungeon.Bake();Trial();}
    public static void Render()=>Begin(false,true);
    [MenuItem("Tools/Final/Record one-take 1080p")]
    public static void FromMenu(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Begin(false,false);}
    static void Begin(bool draft,bool quit)
    {
        EditorSceneManager.OpenScene(FinalStudio.Scene);
        SessionState.SetBool(active,true);SessionState.SetBool(active+"Draft",draft);SessionState.SetBool(active+"Quit",quit);
        SessionState.SetBool(active+"Pass",false);
        // Allow Unity's search index to finish its first delayed editor callback.
        EditorApplication.delayCall+=()=>EditorApplication.delayCall+=()=>EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod] static void Register()
    {
        EditorApplication.playModeStateChanged+=Switch;EditorApplication.update+=Tick;
    }
    static void Switch(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(active,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){
            bool draft=SessionState.GetBool(active+"Draft",true);
            int fps=draft?15:30;
            var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Recordings"));
            Directory.CreateDirectory(dir);
            string path=Path.Combine(dir,draft?"Trial":"Final_202202842_황승경");
            if(File.Exists(path+".mp4"))path+="_"+DateTime.Now.ToString("HHmmss");
            var settings=ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie=ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name="Final_202202842";movie.Enabled=true;
            movie.CaptureAudio=true;
            movie.ImageInputSettings=new GameViewInputSettings{ OutputWidth=draft?1280:1920,OutputHeight=draft?720:1080 };
            movie.OutputFile=path.Replace('\\','/');
            settings.AddRecorderSettings(movie);settings.SetRecordModeToFrameInterval(0,87*fps-1);
            settings.FrameRate=fps;settings.CapFrameRate=false;
            controller=new RecorderController(settings);controller.PrepareRecording();
            controller.StartRecording();startingFrame=Time.frameCount;start=EditorApplication.timeSinceStartup;
            Debug.Log("[Final] Unity Recorder enabled "+path+" @"+fps);
        }else if(state==PlayModeStateChange.EnteredEditMode){
            SessionState.SetBool(active,false);
            if(SessionState.GetBool(active+"Quit",false))EditorApplication.Exit(SessionState.GetBool(active+"Pass",false)?0:4);
        }
    }
    static void Tick()
    {
        if(controller==null||!EditorApplication.isPlaying)return;
        if(EditorApplication.timeSinceStartup-start>530){
            controller.StopRecording();Debug.LogError("Capture timeout");
        }
        if(!controller.IsRecording()&&Time.frameCount>startingFrame+5){
            var g=UnityEngine.Object.FindFirstObjectByType<FinalMission>();
            bool pass=g&&g.Alarm&&g.Hits==3&&g.Deflected>=1&&g.Cuts==4&&g.Retrieved;
            Debug.Log($"[Final] Recording finished. Passed={pass} frames={Time.frameCount-startingFrame}");
            SessionState.SetBool(active+"Pass",pass);controller=null;EditorApplication.ExitPlaymode();
        }
    }
}