using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Third iteration of menu fixes:
///   1. Reduce card footer (button row) height.
///   2. HistoryPanel — recreate the 5 stat boxes from scratch in 2 centered rows (3 + 2).
///      All containers center their content. Title/Header/Scroll get vertical breathing
///      room. Re-wires HistoryPanel's TMP fields after rebuild.
/// </summary>
public static class MenuRevamp3
{
    const string MENU_SCENE = "Assets/Core/Scenes/MenuScene.unity";
    const string V2_FOLDER  = "Assets/Menu/Assets/v2";

    const float BOX_W = 260f;
    const float BOX_H = 200f;
    const float ROW_SPACING = 70f;

    public static void Execute()
    {
        var scene = EditorSceneManager.OpenScene(MENU_SCENE);

        ResizeCardFooter("ARCard_Wrap/ARCard");
        ResizeCardFooter("BrushCard_Wrap/BrushCard");
        ResizeCardFooter("FlossCard_Wrap/FlossCard");
        FixHistoryPanel();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[MenuRevamp3] Done.");
    }

    // ── Cards: shrink footer ─────────────────────────────────────────────────

    static void ResizeCardFooter(string cardRelativePath)
    {
        const string CONTENT = "Canvas/PageContainer/MinijuegosPage/ScrollSection/ScrollRect/Viewport/Content/";
        var card = GameObject.Find(CONTENT + cardRelativePath);
        if (card == null) return;

        var coloredTop = card.transform.Find("ColoredTop") as RectTransform;
        var statusChip = card.transform.Find("StatusChip") as RectTransform;
        var footer     = card.transform.Find("Footer") as RectTransform;
        if (coloredTop == null || statusChip == null || footer == null) return;

        // ColoredTop 52%, StatusChip 16%, Footer 32% — footer is slimmer than before.
        Set(coloredTop, new Vector2(0f, 0.48f), new Vector2(1f, 1f),    Vector2.zero, Vector2.zero);
        Set(statusChip, new Vector2(0f, 0.32f), new Vector2(1f, 0.48f), new Vector2(20f, 8f), new Vector2(-20f, -8f));
        Set(footer,     new Vector2(0f, 0f),    new Vector2(1f, 0.32f), Vector2.zero, Vector2.zero);
        Debug.Log($"[Card] Footer slimmed on {cardRelativePath}");
    }

    // ── HistoryPanel ─────────────────────────────────────────────────────────

    static void FixHistoryPanel()
    {
        GameObject root = null;
        foreach (var rt in Object.FindObjectsOfType<RectTransform>(true))
            if (rt.name == "HistoryPanel") { root = rt.gameObject; break; }
        if (root == null) { Debug.LogWarning("[Hist] HistoryPanel not found."); return; }

        var title  = root.transform.Find("Container/Title")  as RectTransform;
        var header = root.transform.Find("Container/Header") as RectTransform;
        var scroll = root.transform.Find("Container/Scroll") as RectTransform;

        if (title != null)
        {
            title.anchorMin = new Vector2(0.5f, 1f); title.anchorMax = new Vector2(0.5f, 1f);
            title.pivot     = new Vector2(0.5f, 1f);
            title.anchoredPosition = new Vector2(0f, -30f);
            title.sizeDelta = new Vector2(1100f, 110f);
        }
        if (header != null)
        {
            header.anchorMin = new Vector2(0f, 1f); header.anchorMax = new Vector2(1f, 1f);
            header.pivot     = new Vector2(0.5f, 1f);
            header.anchoredPosition = new Vector2(0f, -240f);
            header.sizeDelta = new Vector2(-120f, 740f);
        }
        if (scroll != null)
        {
            scroll.anchorMin = new Vector2(0f, 0f); scroll.anchorMax = new Vector2(1f, 1f);
            scroll.pivot     = new Vector2(0.5f, 0f);
            scroll.anchoredPosition = new Vector2(0f, 0f);
            scroll.sizeDelta = new Vector2(-120f, -1020f);
        }

        // Push Stats up so the rating row at the bottom doesn't overlap row 2.
        var statsRT = root.transform.Find("Container/Header/Stats") as RectTransform;
        if (statsRT != null)
        {
            statsRT.anchorMin = new Vector2(0f, 0f); statsRT.anchorMax = new Vector2(1f, 1f);
            statsRT.pivot     = new Vector2(0.5f, 0.5f);
            statsRT.offsetMin = new Vector2(40f, 140f);
            statsRT.offsetMax = new Vector2(-40f, -30f);
        }

        // Rating row at the bottom of the header — give it a comfortable height.
        var ratingRT = root.transform.Find("Container/Header/Rating") as RectTransform;
        if (ratingRT != null)
        {
            ratingRT.anchorMin = new Vector2(0f, 0f); ratingRT.anchorMax = new Vector2(1f, 0f);
            ratingRT.pivot     = new Vector2(0.5f, 0f);
            ratingRT.anchoredPosition = new Vector2(0f, 30f);
            ratingRT.sizeDelta = new Vector2(0f, 90f);
        }

        var stats = root.transform.Find("Container/Header/Stats") as RectTransform;
        if (stats != null) RecreateStats(stats, root.GetComponent<HistoryPanel>());

        // Rating row centered.
        var rating = root.transform.Find("Container/Header/Rating") as RectTransform;
        if (rating != null)
        {
            var hl = rating.GetComponent<HorizontalLayoutGroup>();
            if (hl != null)
            {
                hl.padding        = new RectOffset(0, 0, 0, 0);
                hl.childAlignment = TextAnchor.MiddleCenter;
                hl.childForceExpandWidth  = false;
                hl.childForceExpandHeight = false;
                hl.spacing        = 24f;
            }
        }

        Debug.Log("[Hist] Stats rebuilt 3+2 centered, vertical gaps added.");
    }

    static void RecreateStats(RectTransform stats, HistoryPanel panel)
    {
        // Wipe all existing children.
        for (int i = stats.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(stats.GetChild(i).gameObject);

        // Configure Stats as a vertical stack, centered.
        var oldHL = stats.GetComponent<HorizontalLayoutGroup>();
        if (oldHL != null) Object.DestroyImmediate(oldHL);
        var vl = stats.GetComponent<VerticalLayoutGroup>() ?? stats.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.spacing                = 40f;
        vl.padding                = new RectOffset(120, 120, 40, 40);
        vl.childAlignment         = TextAnchor.MiddleCenter;
        vl.childControlWidth      = true;
        vl.childControlHeight     = true;
        vl.childForceExpandWidth  = false;
        vl.childForceExpandHeight = false;

        // Row1: 3 boxes. Row2: 2 boxes.
        var row1 = NewRow(stats, "Row1");
        var row2 = NewRow(stats, "Row2");

        TMP_Text streakVal   = BuildBox(row1, "StreakBox",   "Racha",    "racha");
        TMP_Text totalVal    = BuildBox(row1, "TotalBox",    "Total",    "star");
        TMP_Text averageVal  = BuildBox(row1, "AverageBox",  "Promedio", "clock_averag");
        TMP_Text bestVal     = BuildBox(row2, "BestBox",     "Mejor",    "trophy_best");
        TMP_Text sessionsVal = BuildBox(row2, "SessionsBox", "Sesiones", "sessions_count");

        // Re-wire HistoryPanel fields (the originals were destroyed).
        if (panel != null)
        {
            var so = new SerializedObject(panel);
            so.FindProperty("streakValue").objectReferenceValue   = streakVal;
            so.FindProperty("totalValue").objectReferenceValue    = totalVal;
            so.FindProperty("averageValue").objectReferenceValue  = averageVal;
            so.FindProperty("bestValue").objectReferenceValue     = bestVal;
            so.FindProperty("sessionsValue").objectReferenceValue = sessionsVal;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static GameObject NewRow(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(0f, BOX_H);

        var hl = go.AddComponent<HorizontalLayoutGroup>();
        hl.spacing                = ROW_SPACING;
        hl.padding                = new RectOffset(0, 0, 0, 0);
        hl.childAlignment         = TextAnchor.MiddleCenter;
        hl.childControlWidth      = true;
        hl.childControlHeight     = true;
        hl.childForceExpandWidth  = false;
        hl.childForceExpandHeight = false;

        // Shrink-wrap to children's width → row sits centered inside Stats' VerticalLayout.
        var csf = go.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;
        return go;
    }

    static TMP_Text BuildBox(GameObject row, string boxName, string label, string iconFile)
    {
        var box = new GameObject(boxName, typeof(RectTransform));
        box.transform.SetParent(row.transform, false);
        var rt = (RectTransform)box.transform;
        rt.sizeDelta = new Vector2(BOX_W, BOX_H);

        var le = box.AddComponent<LayoutElement>();
        le.preferredWidth  = BOX_W; le.preferredHeight = BOX_H;
        le.minWidth        = BOX_W; le.minHeight       = BOX_H;

        var vl = box.AddComponent<VerticalLayoutGroup>();
        vl.spacing            = 8f;
        vl.padding            = new RectOffset(8, 8, 8, 8);
        vl.childAlignment     = TextAnchor.MiddleCenter;
        vl.childControlWidth  = true;
        vl.childControlHeight = false;
        vl.childForceExpandWidth  = true;
        vl.childForceExpandHeight = false;

        // Icon
        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(box.transform, false);
        var iconImg = iconGo.GetComponent<Image>();
        iconImg.preserveAspect = true;
        var spr = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/{iconFile}.png");
        if (spr == null) spr = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Menu/Assets/images/{iconFile}.png");
        if (spr != null) iconImg.sprite = spr;
        var iconLE = iconGo.AddComponent<LayoutElement>();
        iconLE.preferredHeight = 90f; iconLE.preferredWidth = 90f;

        // Value (the field referenced by HistoryPanel for live updates)
        var valueGo = new GameObject("Value", typeof(RectTransform));
        valueGo.transform.SetParent(box.transform, false);
        var value = valueGo.AddComponent<TextMeshProUGUI>();
        value.text = "0"; value.fontSize = 60; value.fontStyle = FontStyles.Bold;
        value.alignment = TextAlignmentOptions.Center;
        value.color = new Color(0.15f, 0.15f, 0.18f, 1f);
        value.raycastTarget = false;
        AssignTmpFont(value);
        var valLE = valueGo.AddComponent<LayoutElement>();
        valLE.preferredHeight = 72f;

        // Label
        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(box.transform, false);
        var lbl = labelGo.AddComponent<TextMeshProUGUI>();
        lbl.text = label; lbl.fontSize = 32; lbl.alignment = TextAlignmentOptions.Center;
        lbl.color = new Color(0.4f, 0.4f, 0.45f, 1f);
        lbl.raycastTarget = false;
        AssignTmpFont(lbl);
        var lblLE = labelGo.AddComponent<LayoutElement>();
        lblLE.preferredHeight = 38f;

        return value;
    }

    static void AssignTmpFont(TMP_Text tmp)
    {
        var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (f != null) tmp.font = f;
    }

    static void Set(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.offsetMin = oMin; rt.offsetMax = oMax;
    }
}
