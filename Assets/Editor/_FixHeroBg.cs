using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class _FixHeroBg
{
    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Core/Scenes/MenuScene.unity");

        var heroMsg = GameObject.Find("Canvas/PageContainer/MinijuegosPage/HeroPanel/HeroMessage");
        if (heroMsg == null) { Debug.LogWarning("[FixBg] HeroMessage not found."); return; }
        var heroPanel = heroMsg.transform.parent;

        // Find or relocate MessageBg so it sits as a sibling of HeroMessage,
        // before HeroMessage in the hierarchy → renders behind it.
        var msgBgChild = heroMsg.transform.Find("MessageBg");
        GameObject bgGO;
        if (msgBgChild != null)
        {
            bgGO = msgBgChild.gameObject;
            bgGO.transform.SetParent(heroPanel, worldPositionStays: false);
        }
        else
        {
            bgGO = new GameObject("MessageBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgGO.transform.SetParent(heroPanel, false);
        }

        // Sync transform to match HeroMessage's footprint.
        var msgRT = (RectTransform)heroMsg.transform;
        var bgRT  = (RectTransform)bgGO.transform;
        bgRT.anchorMin = msgRT.anchorMin;
        bgRT.anchorMax = msgRT.anchorMax;
        bgRT.pivot     = msgRT.pivot;
        bgRT.anchoredPosition = msgRT.anchoredPosition;
        bgRT.sizeDelta = msgRT.sizeDelta;

        // Render BEFORE the text by giving it a lower sibling index than HeroMessage.
        bgRT.SetSiblingIndex(Mathf.Max(0, heroMsg.transform.GetSiblingIndex() - 0));
        heroMsg.transform.SetSiblingIndex(bgRT.GetSiblingIndex() + 1);

        var img = bgGO.GetComponent<Image>() ?? bgGO.AddComponent<Image>();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Menu/Assets/v2/hero_message_bg.png");
        if (sprite != null) img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        img.raycastTarget = false;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[FixBg] MessageBg relocated and re-wired.");
    }
}
