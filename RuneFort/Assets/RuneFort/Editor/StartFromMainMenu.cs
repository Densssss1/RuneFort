using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class StartFromMainMenu
{
    private const string MainMenuPath = "Assets/RuneFort/Scenes/MainMenu.unity";

    static StartFromMainMenu()
    {
        EditorApplication.delayCall += ApplyStartScene;
    }

    private static void ApplyStartScene()
    {
        SceneAsset menuScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath);
        if (menuScene != null)
            EditorSceneManager.playModeStartScene = menuScene;
    }
}
