using Survive.Waves;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Survive.Editor.Planner
{
    [InitializeOnLoad]
    internal static class PlannerPreview
    {
        private const string Previous = "Survive.Planner.PreviousScene";
        internal const string ScenePath = "Assets/Scenes/ShelterDefense.unity";

        static PlannerPreview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) Restore();
            };
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) Restore();
            };
        }

        internal static void Launch(int number, bool entireNight)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || number < 1) return;
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (!scene) throw new BuildFailedException("ShelterDefense scene missing.");
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
            SessionState.SetInt(FirstWaveController.PlannerWaveKey, number);
            SessionState.SetBool(FirstWaveController.PlannerNightKey, entireNight);
            EditorSceneManager.playModeStartScene = scene;
            EditorApplication.EnterPlaymode();
        }

        private static void Restore()
        {
            if (SessionState.GetInt(FirstWaveController.PlannerWaveKey, 0) == 0) return;
            SessionState.EraseInt(FirstWaveController.PlannerWaveKey);
            SessionState.EraseBool(FirstWaveController.PlannerNightKey);
            string path = SessionState.GetString(Previous, "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path) ? null :
                AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            SessionState.EraseString(Previous);
        }
    }

    internal sealed class PlannerBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var campaign = AssetDatabase.LoadAssetAtPath<WaveCampaign>(PlannerDraft.Path);
            string error = campaign ? campaign.ValidationError() : "Campaign asset missing.";
            if (error != null) throw new BuildFailedException("Game Planner • " + error);
        }
    }
}
