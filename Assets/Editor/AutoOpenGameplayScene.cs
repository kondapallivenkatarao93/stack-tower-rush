using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace StackTowerRush.Editor
{
    /// <summary>
    /// Automatically runs StackTowerRushBuilder.BuildAll() once if Gameplay.unity has not yet been generated,
    /// leaving Assets/Scenes/Gameplay.unity open in the Unity Editor.
    /// </summary>
    [InitializeOnLoad]
    public static class AutoOpenGameplayScene
    {
        private const string SessionKey = "StackTowerRush_AutoBuiltGameplay_v2";
        private const string GameplayPath = "Assets/Scenes/Gameplay.unity";

        static AutoOpenGameplayScene()
        {
            EditorApplication.delayCall += TryBuildAndOpenGameplay;
        }

        private static void TryBuildAndOpenGameplay()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (File.Exists(GameplayPath))
            {
                return;
            }

            if (SessionState.GetBool(SessionKey, false))
            {
                return;
            }

            SessionState.SetBool(SessionKey, true);
            StackTowerRushBuilder.BuildAll();

            if (File.Exists(GameplayPath) &&
                EditorSceneManager.GetActiveScene().path != GameplayPath)
            {
                EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Single);
            }
        }
    }
}
