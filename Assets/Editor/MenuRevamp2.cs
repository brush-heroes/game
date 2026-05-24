using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Second pass of menu fixes:
///   1. Stack each minigame card vertically — thumbnail / status chip / footer (title + buttons).
///   2. Make the status chip itself a button that opens the history.
///   3. Place the history button as a sibling of the play button (no longer overlapping).
///   4. HistoryPanel — solid light bluish-white background, larger fonts, more horizontal padding,
///      black title.
/// </summary>
public static class MenuRevamp2
{
    const string MENU_SCENE = "Assets/Core/Scenes/MenuScene.unity";
    const string V2_FOLDER  = "Assets/Menu/Assets/v2";

    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(MENU_SCENE);

        RestructureCard("ARCard_Wrap/ARCard");
        RestructureCard("BrushCard_Wrap/BrushCard");
        RestructureCard("FlossCard_Wrap/FlossCard");
        FixHistoryPanel();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[MenuRevamp2] Done.");
    }

    // ── Cards ────────────────────────────────────────────────────────────────

    static void RestructureCard(string cardRelativePath)
    {
        const string CONTENT = "Canvas/PageContainer/MinijuegosPage/ScrollSection/ScrollRect/Viewport/Content/";
        var card = GameObject.Find(CONTENT + cardRelativePath);
        if (card == null) { Debug.LogWarning($"[Card] Not found: {cardRelativePath}"); return; }

        var coloredTop = card.transform.Find("ColoredTop") as RectTransform;
        var statusChip = card.transform.Find("StatusChip") as RectTransform;
        var footer     = card.transform.Find("Footer") as RectTransform;
        if (coloredTop == null || statusChip == null || footer == null)
        {
            Debug.LogWarning($"[Card] Missing children on {cardRelativePath}");
            return;
        }

        // Vertical layout: top 45% miniatura, 15% chip, 40% footer.
        SetAnchorsAndOffsets(coloredTop, new Vector2(0f, 0.55f), new Vector2(1f, 1f),  Vector2.zero, Vector2.zero);
        SetAnchorsAndOffsets(statusChip, new Vector2(0f, 0.40f), new Vector2(1f, 0.55f), new Vector2(20f, 8f), new Vector2(-20f, -8f));
        SetAnchorsAndOffsets(footer,     new Vector2(0f, 0.00f), new Vector2(1f, 0.40f), Vector2.zero, Vector2.zero);

        // Footer children: title (top half), desc (bottom half), play+history buttons (right side).
        ApplyChildRect(footer, "CardTitle", new Vector2(0.02f, 0.55f), new Vector2(0.55f, 1f),  Vector2.zero, Vector2.zero);
        ApplyChildRect(footer, "CardDesc",  new Vector2(0.02f, 0.00f), new Vector2(0.55f, 0.55f), Vector2.zero, Vector2.zero);

        // Play button: smaller, in the right side; History button: square to the right of play.
        ApplyChildRect(footer, "PlayBtn",    new Vector2(0.56f, 0.12f), new Vector2(0.80f, 0.88f), Vector2.zero, Vector2.zero);
        var hist = footer.Find("HistoryBtn") as RectTransform;
        if (hist != null)
        {
            // Reset pivot/anchor to a clean rectangle next to the play button.
            hist.anchorMin = new Vector2(0.82f, 0.12f);
            hist.anchorMax = new Vector2(0.98f, 0.88f);
            hist.pivot     = new Vector2(0.5f, 0.5f);
            hist.anchoredPosition = Vector2.zero;
            hist.sizeDelta = Vector2.zero;
        }

        // Make the status chip itself a button — GameCardUI subscribes to it at runtime.
        var chipGO  = statusChip.gameObject;
        var chipBtn = chipGO.GetComponent<Button>() ?? chipGO.AddComponent<Button>();
        var chipImg = chipGO.GetComponent<Image>();
        if (chipImg != null) chipBtn.targetGraphic = chipImg;

        var gcu = card.GetComponent<GameCardUI>();
        if (gcu != null)
        {
            var so = new SerializedObject(gcu);
            so.FindProperty("statusChipButton").objectReferenceValue = chipBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Debug.Log($"[Card] Restructured {cardRelativePath}");
    }

    // ── HistoryPanel ─────────────────────────────────────────────────────────

    static void FixHistoryPanel()
    {
        GameObject root = null;
        foreach (var rt in Object.FindObjectsOfType<RectTransform>(true))
            if (rt.name == "HistoryPanel") { root = rt.gameObject; break; }
        if (root == null) { Debug.LogWarning("[Hist] HistoryPanel not found."); return; }

        // 1. Background → solid light bluish-white, no sprite.
        var rootImg = root.GetComponent<Image>();
        if (rootImg != null)
        {
            rootImg.sprite = null;
            rootImg.color  = new Color(0.93f, 0.96f, 1f, 1f); // very light blue/white
        }

        // 2. Title — bigger and black.
        var title = root.transform.Find("Container/Title")?.GetComponent<TextMeshProUGUI>();
        if (title != null)
        {
            title.fontSize  = 80;
            title.color     = Color.black;
            title.fontStyle = FontStyles.Bold;
        }

        // 3. Header — increase horizontal padding so text doesn't touch rounded ends.
        var stats = root.transform.Find("Container/Header/Stats") as RectTransform;
        if (stats != null)
        {
            stats.offsetMin = new Vector2(90f, 100f);
            stats.offsetMax = new Vector2(-90f, -30f);
        }
        var rating = root.transform.Find("Container/Header/Rating") as RectTransform;
        if (rating != null)
        {
            // Centered row; widen by giving inner horizontal padding via spacing & label width.
            var hl = rating.GetComponent<HorizontalLayoutGroup>();
            if (hl != null) { hl.padding = new RectOffset(80, 80, 0, 0); }
        }

        // 4. Bigger fonts across the panel.
        foreach (var tmp in root.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            string n = tmp.name;
            if      (n == "Value")    tmp.fontSize = 60;
            else if (n == "Label")    tmp.fontSize = 32;
            else if (n == "RatingLabel") { tmp.fontSize = 50; tmp.color = new Color(0.1f, 0.1f, 0.12f, 1f); }
            else if (n == "Date")     tmp.fontSize = 38;
            else if (n == "Score")    tmp.fontSize = 46;
            else if (n == "Duration") tmp.fontSize = 38;
        }

        // 5. Bigger row prefab so the larger fonts fit.
        var rowTemplate = root.transform.Find("SessionRowTemplate") as RectTransform;
        if (rowTemplate != null)
        {
            rowTemplate.sizeDelta = new Vector2(rowTemplate.sizeDelta.x, 120f);
            var le = rowTemplate.GetComponent<LayoutElement>();
            if (le != null) le.preferredHeight = 120f;
        }

        // 6. Slightly taller header to accommodate larger stat fonts.
        var header = root.transform.Find("Container/Header") as RectTransform;
        if (header != null)
        {
            header.sizeDelta = new Vector2(header.sizeDelta.x, 380f);
        }

        Debug.Log("[Hist] HistoryPanel visuals updated.");
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    static void SetAnchorsAndOffsets(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    static void ApplyChildRect(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var t = parent.Find(name);
        if (t == null) return;
        var rt = t as RectTransform;
        SetAnchorsAndOffsets(rt, anchorMin, anchorMax, offsetMin, offsetMax);
    }
}
