using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

namespace Survive.Menus
{
    // Only the build copy receives generated curves. The editable scene stays small.
    public sealed class MenuSpeechBake : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var broadcast in root.GetComponentsInChildren<MenuBroadcast>(true))
                    broadcast.BakeSpeech();
        }
    }
}
