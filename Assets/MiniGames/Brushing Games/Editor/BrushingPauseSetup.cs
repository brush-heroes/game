using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushingPauseSetup.cs (Editor)
*
* Purpose: Crea y cablea la UI de pausa en BrushingGame (PauseScreen, PauseButton, BrushingPauseManager).
*
* Funciones en este archivo:
*   - Run() / RunFromMenu() [MenuItem Tools/Brushing Games/Setup Pause Screen].
*   - CreatePauseScreen, CreatePauseButton, WirePauseManager (privados).
*
* Referenciado desde:
*   - Menú Unity: Tools → Brushing Games → Setup Pause Screen.
*   - BrushingPauseManager.cs (runtime).
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public static class BrushingPauseSetup
{
    private const string ScenePath = "Assets/MiniGames/Brushing Games/Scenes/BrushingGame.unity";
    private const string MenuPath = "Tools/Brushing Games/Setup Pause Screen";

    [MenuItem(MenuPath)]
    public static void RunFromMenu() => Run();

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);

        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[BrushingPauseSetup] No Canvas in BrushingGame.");
            return;
        }

        CameraTestInput gameFlow = Object.FindObjectOfType<CameraTestInput>();
        if (gameFlow == null)
            Debug.LogWarning("[BrushingPauseSetup] CameraTestInput not found — assign gameFlow manually.");

        TMP_FontAsset tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        CanvasGroup pauseScreen = CreateOrGetPauseScreen(canvas.transform, tmpFont);
        GameObject pauseButtonRoot = CreateOrGetPauseButton(canvas.transform, tmpFont);
        ApplyPauseButtonLayout(pauseButtonRoot.GetComponent<RectTransform>());
        BrushingPauseManager pauseManager = CreateOrGetPauseManager(canvas.transform);

        WirePauseManager(pauseManager, pauseScreen, pauseButtonRoot, gameFlow);
        WireButton(pauseButtonRoot.GetComponent<Button>(), pauseManager.OnPauseButtonPressed);

        var resumeBtn = pauseScreen.transform.Find("ResumeButton")?.GetComponent<Button>();
        var menuBtn = pauseScreen.transform.Find("MenuButton")?.GetComponent<Button>();
        WireButton(resumeBtn, pauseManager.OnResumeButtonPressed);
        WireButton(menuBtn, pauseManager.OnPauseMenuButtonPressed);

        // Hidden until BrushingPauseManager shows it during gameplay.
        pauseButtonRoot.SetActive(false);
        SetCanvasGroupVisible(pauseScreen, false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BrushingPauseSetup] Pause UI created and wired in BrushingGame.");
    }

    static CanvasGroup CreateOrGetPauseScreen(Transform canvas, TMP_FontAsset font)
    {
        Transform existing = canvas.Find("PauseScreen");
        if (existing != null)
        {
            var cg = existing.GetComponent<CanvasGroup>();
            if (cg == null) cg = existing.gameObject.AddComponent<CanvasGroup>();
            return cg;
        }

        var panelGO = new GameObject("PauseScreen",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        panelGO.transform.SetParent(canvas, false);

        var panelRT = (RectTransform)panelGO.transform;
        panelRT.anchorMin = Vector2.zero;
        panelRT.anchorMax = Vector2.one;
        panelRT.offsetMin = Vector2.zero;
        panelRT.offsetMax = Vector2.zero;

        var panelImg = panelGO.GetComponent<Image>();
        panelImg.color = new Color(0f, 0f, 0f, 0.75f);
        panelImg.raycastTarget = true;

        CreateLabel(panelGO.transform, "PauseTitle", "Pausa",
            new Vector2(0.2f, 0.6f), new Vector2(0.8f, 0.72f), 72, font, bold: true);

        CreateButton(panelGO.transform, "ResumeButton", "Continuar",
            new Vector2(0.2f, 0.46f), new Vector2(0.8f, 0.58f), font);

        CreateButton(panelGO.transform, "MenuButton", "Menú",
            new Vector2(0.2f, 0.32f), new Vector2(0.8f, 0.44f), font);

        return panelGO.GetComponent<CanvasGroup>();
    }

    static GameObject CreateOrGetPauseButton(Transform canvas, TMP_FontAsset font)
    {
        Transform existing = canvas.Find("PauseButton");
        if (existing != null)
            return existing.gameObject;

        var btnGO = new GameObject("PauseButton",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(canvas, false);

        var btnImg = btnGO.GetComponent<Image>();
        btnImg.color = new Color(0f, 0f, 0f, 0.35f);

        CreateLabel(btnGO.transform, "Label", "II",
            Vector2.zero, Vector2.one, 48, font, bold: true, stretch: true);

        return btnGO;
    }

    /// <summary>Centro superior del canvas (el score ocupa la esquina derecha).</summary>
    static void ApplyPauseButtonLayout(RectTransform btnRT)
    {
        if (btnRT == null)
            return;

        btnRT.anchorMin = new Vector2(0.5f, 1f);
        btnRT.anchorMax = new Vector2(0.5f, 1f);
        btnRT.pivot = new Vector2(0.5f, 1f);
        btnRT.anchoredPosition = new Vector2(0f, -24f);
        btnRT.sizeDelta = new Vector2(120f, 120f);
    }

    static BrushingPauseManager CreateOrGetPauseManager(Transform canvas)
    {
        var existing = Object.FindObjectOfType<BrushingPauseManager>();
        if (existing != null)
            return existing;

        var go = new GameObject("BrushingPauseController");
        go.transform.SetParent(canvas, false);
        return go.AddComponent<BrushingPauseManager>();
    }

    static void WirePauseManager(BrushingPauseManager mgr, CanvasGroup pauseScreen,
        GameObject pauseButtonRoot, CameraTestInput gameFlow)
    {
        var so = new SerializedObject(mgr);
        so.FindProperty("pauseScreen").objectReferenceValue = pauseScreen;
        so.FindProperty("pauseButtonRoot").objectReferenceValue = pauseButtonRoot;
        so.FindProperty("gameFlow").objectReferenceValue = gameFlow;
        so.FindProperty("menuSceneName").stringValue = "MenuScene";
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void WireButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null || action == null)
            return;

        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(btn.onClick, i);

        UnityEventTools.AddPersistentListener(btn.onClick, action);
    }

    static void CreateLabel(Transform parent, string name, string text,
        Vector2 anchorMin, Vector2 anchorMax, int fontSize, TMP_FontAsset font,
        bool bold = false, bool stretch = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;

        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        var label = go.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = fontSize;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.color = Color.white;
        label.raycastTarget = false;
        if (font != null) label.font = font;
    }

    static Button CreateButton(Transform parent, string name, string labelText,
        Vector2 anchorMin, Vector2 anchorMax, TMP_FontAsset font)
    {
        var btnGO = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGO.transform.SetParent(parent, false);

        var rt = (RectTransform)btnGO.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = btnGO.GetComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.92f);

        var btn = btnGO.GetComponent<Button>();
        btn.targetGraphic = img;

        CreateLabel(btnGO.transform, "Label", labelText,
            Vector2.zero, Vector2.one, 48, font, bold: true, stretch: true);

        var label = btnGO.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null) label.color = Color.black;

        return btn;
    }

    static void SetCanvasGroupVisible(CanvasGroup cg, bool visible)
    {
        if (cg == null) return;
        cg.alpha = visible ? 1f : 0f;
        cg.interactable = visible;
        cg.blocksRaycasts = visible;
    }
}
