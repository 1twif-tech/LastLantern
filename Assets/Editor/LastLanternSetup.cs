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
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            FixCharacterAnimations();
            if (!File.Exists(ScenePath)) CreateScene();
        }

        [MenuItem("Last Lantern/Rebuild Game Scene")]
        public static void CreateScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Game").AddComponent<GameManager>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Last Lantern] Scene ready: " + ScenePath + " - press Play!");
        }

        [MenuItem("Last Lantern/Fix Character Animations")]
        public static void FixCharacterAnimations()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/Graveyard" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileName(path).StartsWith("character-")) continue;
                if (AssetImporter.GetAtPath(path) is ModelImporter mi && mi.animationType != ModelImporterAnimationType.Legacy)
                {
                    mi.animationType = ModelImporterAnimationType.Legacy;
                    mi.importAnimation = true;
                    mi.SaveAndReimport();
                }
            }
        }
    }

    public class GraveyardModelPostprocessor : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').Contains("Resources/Graveyard/")) return;
            var mi = (ModelImporter)assetImporter;
            if (Path.GetFileName(assetPath).StartsWith("character-"))
            {
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.importAnimation = true;
            }
            else
            {
                mi.importAnimation = false;
                mi.animationType = ModelImporterAnimationType.None;
            }
        }
    }
}
