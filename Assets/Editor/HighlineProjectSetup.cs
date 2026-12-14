#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class HighlineProjectSetup
{
    private const string ScenePath = "Assets/Scenes/Highline.unity";

    static HighlineProjectSetup()
    {
        EditorApplication.delayCall += ConfigureProject;
    }

    private static void ConfigureProject()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        string absoluteScenePath = Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName, ScenePath);
        if (!File.Exists(absoluteScenePath))
        {
            if (!AssetDatabase.CopyAsset("Assets/Scenes/SampleScene.unity", ScenePath)) return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) return;

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        Scene active = SceneManager.GetActiveScene();
        // Unity briefly activates a Temp/__Backupscenes scene during script reloads.
        // Do not treat that temporary path as a deleted legacy game scene.
        bool isOldGameScene = active.name == "LastLightMaze" || active.name == "LastLight";
        if (isOldGameScene)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }
}
#endif
