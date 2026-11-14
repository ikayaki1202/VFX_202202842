using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DragonTreasure
{
    public static class PracticeMapUpgrade
    {
        const string OriginalMap = "Assets/Mid/PracticeMap/KNU_VFX_202202842.unity";
        [MenuItem("용의 보물/기존 실습 맵으로 이전")]
        public static string Migrate()
        {
            var main = SceneManager.GetActiveScene();
            var seq = UnityEngine.Object.FindFirstObjectByType<DragonTreasureSequence>();
            if (seq.stageRoot != null) return "Already migrated";
            const string backup = "Assets/Mid/Scenes/202202842_황승경_초안.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(backup) == null) AssetDatabase.CopyAsset(main.path, backup);
            seq.SampleAt(0, true);
            var map = SceneManager.GetSceneByPath(OriginalMap);
            if (!map.isLoaded) map = EditorSceneManager.OpenScene(OriginalMap, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(main);
            var oldRoots = main.GetRootGameObjects();
            var stage = new GameObject("CinematicStage_OriginalHangar").transform;
            foreach (var root in oldRoots) root.transform.SetParent(stage, false);
            stage.position = new Vector3(-203, 0, 474);
            stage.rotation = Quaternion.Euler(0, 180, 0);
            seq.stageRoot = stage;
            var dungeon = stage.Find("02_Dungeon_OneCorridor_OneTreasureRoom");
            if (dungeon) UnityEngine.Object.DestroyImmediate(dungeon.gameObject);

            var environment = new GameObject("OriginalPracticeMap_KNU_VFX_202202842").transform;
            foreach (var root in map.GetRootGameObjects())
            {
                SceneManager.MoveGameObjectToScene(root, main);
                root.transform.SetParent(environment, true);
                // Retain the original exercise rig and lighting for reference.
                // The cinematic has its own camera, input and night lighting.
                if (root.name == "Character_VFX" || root.name == "Lights" || root.name == "FX") root.SetActive(false);
            }
            EditorSceneManager.CloseScene(map, true);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.23f, .27f, .34f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.012f,.022f,.035f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .014f;
            seq.SampleAt(0, true);
            seq.GetComponent<CourseVfxBridge>().SampleAt(0,true);
            seq.autoPlay = true;
            EditorSceneManager.MarkSceneDirty(main);
            EditorSceneManager.SaveScene(main, DragonTreasureBuilder.ScenePath);
            AssetDatabase.SaveAssets();
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.LookAt(new Vector3(-203,5,460), Quaternion.Euler(20,180,0), 32);
            return "Original map preserved; sequence at " + stage.position;
        }
    }
}
