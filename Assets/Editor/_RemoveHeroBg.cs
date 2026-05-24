using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class _RemoveHeroBg
{
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Core/Scenes/MenuScene.unity");

        // The hero_message_bg sprite's shape doesn't match the HeroMessage TMP footprint —
        // it makes the panel look messy. Removing the MessageBg child until the asset is reworked.
        var heroPanel = GameObject.Find("Canvas/PageContainer/MinijuegosPage/HeroPanel");
        if (heroPanel != null)
        {
            var bg = heroPanel.transform.Find("MessageBg");
            if (bg != null)
            {
                Object.DestroyImmediate(bg.gameObject);
                Debug.Log("[HeroBg] MessageBg removed.");
            }
            var heroMsg = heroPanel.transform.Find("HeroMessage");
            if (heroMsg != null)
            {
                var inside = heroMsg.Find("MessageBg");
                if (inside != null)
                {
                    Object.DestroyImmediate(inside.gameObject);
                    Debug.Log("[HeroBg] HeroMessage/MessageBg removed.");
                }
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
