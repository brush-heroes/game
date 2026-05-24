using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class _PreviewHistory
{
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Core/Scenes/MenuScene.unity");
        var hp = GameObject.Find("Canvas/HistoryPanel");
        if (hp == null)
        {
            // Try inactive search via transforms (Find skips inactive)
            foreach (var rt in Object.FindObjectsOfType<RectTransform>(true))
                if (rt.name == "HistoryPanel") { hp = rt.gameObject; break; }
        }
        if (hp != null)
        {
            hp.SetActive(true);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Preview] HistoryPanel active.");
        }
    }

    public static void Hide()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Core/Scenes/MenuScene.unity");
        GameObject hp = null;
        foreach (var rt in Object.FindObjectsOfType<RectTransform>(true))
            if (rt.name == "HistoryPanel") { hp = rt.gameObject; break; }
        if (hp != null)
        {
            hp.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
