using UnityEngine;
using UnityEngine.SceneManagement;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Scene switching used by the demos (Gunsmith ⇄ FPS_Range). Scenes listed in Build Settings load normally;
    /// in the editor a scene that is not listed is still found by name and loaded, so the demos work right after import.
    /// </summary>
    public static class KitScenes
    {
        /// <summary>True if <see cref="Load"/> can open the scene (file name without extension).</summary>
        public static bool CanLoad(string sceneName) =>
            Application.CanStreamedLevelBeLoaded(sceneName) || EditorScenePath(sceneName) != null;

        /// <summary>Loads <paramref name="sceneName"/> (file name without extension) in single mode.</summary>
        public static void Load(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadScene(sceneName);
                return;
            }
#if UNITY_EDITOR
            var path = EditorScenePath(sceneName);
            if (path != null)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            Debug.LogError($"[LPWK] Scene '{sceneName}' was not found. Add it to File > Build Settings > Scenes In Build.");
        }

        static string EditorScenePath(string sceneName)
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(sceneName)) return null;
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets(sceneName + " t:Scene"))
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName) return path;
            }
#endif
            return null;
        }
    }
}
