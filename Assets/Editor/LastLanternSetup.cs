using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastLantern.EditorTools
{
    [InitializeOnLoad]
    public static class LastLanternSetup
    {
        const string ScenePath = "Assets/Scenes/LastLantern.unity";

        static LastLanternSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode && !File.Exists(ScenePath)) CreateScene();
            };
        }

        [MenuItem("Last Lantern/Rebuild Game Scene")]
        public static void CreateScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Game").AddComponent<GameManager>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Last Lantern] Scene ready: " + ScenePath);
        }
    }
}
