using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-shot setup for the menu revamp:
///   1. Imports the v2 PNGs as Sprite (2D and UI).
///   2. Removes the Calendar page + bottom nav from MenuScene.
///   3. Adds the MenuAudioManager with the menu soundtrack.
///   4. Builds the HistoryPanel UI hierarchy and wires it.
///   5. Adds History button + status chip to each minijuego card.
///   6. Wires hero_message_bg.
///   7. Adds BrushingSessionRecorder + FlossSessionRecorder to their respective scenes.
/// Idempotent — re-running detects existing pieces and skips them where possible.
/// </summary>
public static class MenuRevamp
{
    const string V2_FOLDER   = "Assets/Menu/Assets/v2";
    const string MENU_SCENE  = "Assets/Core/Scenes/MenuScene.unity";
    const string SOUNDTRACK  = "Assets/Menu/Assets/sound/soundtrack.mp3";
    const string BG_SPRITE   = "Assets/Menu/Assets/images/background_sprite.png";

    [MenuItem("Tools/Menu Revamp/Run all")]
    public static void RunAll()
    {
        ConvertV2ToSprites();
        AddRecorders();
        SetupMenuScene();
        Debug.Log("[MenuRevamp] Done.");
    }

    // ───────────────────────────────────────────────────────────────────────
    // 1. Texture import settings
    // ───────────────────────────────────────────────────────────────────────

    static void ConvertV2ToSprites()
    {
        if (!Directory.Exists(V2_FOLDER)) { Debug.LogWarning($"[v2] Folder not found: {V2_FOLDER}"); return; }
        int n = 0;
        foreach (string path in Directory.GetFiles(V2_FOLDER, "*.png"))
        {
            string assetPath = path.Replace('\\', '/');
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) continue;
            if (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single) continue;
            imp.textureType         = TextureImporterType.Sprite;
            imp.spriteImportMode    = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
            n++;
        }
        Debug.Log($"[v2] {n} PNG(s) re-imported as Sprite.");
    }

    // ───────────────────────────────────────────────────────────────────────
    // 7. Session recorders for the other 2 minijuegos
    // ───────────────────────────────────────────────────────────────────────

    static void AddRecorders()
    {
        AddRecorderTo<BrushingSessionRecorder>(
            "Assets/MiniGames/Brushing Games/Scenes/BrushingGame.unity", "BrushingSessionRecorder");

        AddRecorderTo<FlossSessionRecorder>(
            "Assets/MiniGames/DentalFlossGame/Scenes/Game.unity", "FlossSessionRecorder");

        AddRecorderTo<FlossSessionRecorder>(
            "Assets/MiniGames/DentalFlossGame/Scenes/DentalFlossGame.unity", "FlossSessionRecorder");
    }

    static void AddRecorderTo<T>(string scenePath, string goName) where T : Component
    {
        if (!File.Exists(scenePath)) { Debug.LogWarning($"[Recorder] Scene not found: {scenePath}"); return; }
        var scene = EditorSceneManager.OpenScene(scenePath);
        if (Object.FindObjectOfType<T>(true) != null)
        {
            Debug.Log($"[Recorder] {scenePath}: {typeof(T).Name} already present.");
            return;
        }
        var go = new GameObject(goName);
        go.AddComponent<T>();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Recorder] {scenePath}: added {typeof(T).Name}.");
    }

    // ───────────────────────────────────────────────────────────────────────
    // 2 + 3 + 4 + 5 + 6 — All MenuScene changes
    // ───────────────────────────────────────────────────────────────────────

    static void SetupMenuScene()
    {
        var scene = EditorSceneManager.OpenScene(MENU_SCENE);

        RemoveCalendarAndBottomNav();
        EnsureMenuAudioManager();
        WireHeroMessageBg();
        BuildHistoryPanel();
        WireCardsHistoryAndStatus();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void RemoveCalendarAndBottomNav()
    {
        // Delete the CalendarioPage and the entire BottomNavBar — the menu is single-page now.
        var cal = GameObject.Find("Canvas/PageContainer/CalendarioPage");
        if (cal != null) { Object.DestroyImmediate(cal); Debug.Log("[Remove] CalendarioPage deleted."); }

        var nav = GameObject.Find("Canvas/BottomNavBar");
        if (nav != null) { Object.DestroyImmediate(nav); Debug.Log("[Remove] BottomNavBar deleted."); }

        // Remove the BottomNavController component (and any other references) if still around.
        var bnc = Object.FindObjectOfType<BottomNavController>(true);
        if (bnc != null) Object.DestroyImmediate(bnc);
    }

    static void EnsureMenuAudioManager()
    {
        var existing = Object.FindObjectOfType<MenuAudioManager>(true);
        if (existing == null)
        {
            var go = new GameObject("MenuAudioManager");
            existing = go.AddComponent<MenuAudioManager>();
        }
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SOUNDTRACK);
        if (clip == null) { Debug.LogWarning("[Audio] soundtrack.mp3 not found."); return; }

        var so = new SerializedObject(existing);
        var prop = so.FindProperty("soundtrack");
        if (prop != null) { prop.objectReferenceValue = clip; so.ApplyModifiedPropertiesWithoutUndo(); }
        Debug.Log("[Audio] MenuAudioManager wired with soundtrack.mp3.");
    }

    static void WireHeroMessageBg()
    {
        var heroMsg = GameObject.Find("Canvas/PageContainer/MinijuegosPage/HeroPanel/HeroMessage");
        if (heroMsg == null) return;
        var img = heroMsg.GetComponent<Image>();
        Sprite bg = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/hero_message_bg.png");
        if (img == null)
        {
            // Add a background Image behind the TMP text.
            var bgGo = new GameObject("MessageBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgGo.transform.SetParent(heroMsg.transform, false);
            var rt = (RectTransform)bgGo.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            bgGo.transform.SetAsFirstSibling();
            img = bgGo.GetComponent<Image>();
        }
        if (bg != null) { img.sprite = bg; img.type = Image.Type.Sliced; img.preserveAspect = false; }
        Debug.Log("[Hero] hero_message_bg wired.");
    }

    // ── History Panel ────────────────────────────────────────────────────────

    static void BuildHistoryPanel()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null) { Debug.LogError("[History] Canvas not found."); return; }

        // Skip if already built.
        if (canvas.transform.Find("HistoryPanel") != null)
        {
            Debug.Log("[History] HistoryPanel already present — leaving it as-is.");
            return;
        }

        // ── Root overlay ──
        var root = NewUI(canvas.transform, "HistoryPanel", out var rootRT);
        rootRT.anchorMin = Vector2.zero; rootRT.anchorMax = Vector2.one;
        rootRT.offsetMin = Vector2.zero; rootRT.offsetMax = Vector2.zero;
        var rootImg = root.AddComponent<Image>();
        rootImg.color = new Color(1f, 1f, 1f, 1f);
        var rootBg = AssetDatabase.LoadAssetAtPath<Sprite>(BG_SPRITE);
        if (rootBg != null) rootImg.sprite = rootBg;
        rootImg.raycastTarget = true;
        var panel = root.AddComponent<HistoryPanel>();

        // Container inside root
        var content = NewUI(root.transform, "Container", out var contentRT);
        contentRT.anchorMin = Vector2.zero; contentRT.anchorMax = Vector2.one;
        contentRT.offsetMin = new Vector2(60f, 60f); contentRT.offsetMax = new Vector2(-60f, -60f);

        // ── Back button (top-left) ──
        var back = NewUI(contentRT, "BackButton", out var backRT);
        backRT.anchorMin = new Vector2(0f, 1f); backRT.anchorMax = new Vector2(0f, 1f);
        backRT.pivot     = new Vector2(0f, 1f);
        backRT.anchoredPosition = new Vector2(0f, 0f);
        backRT.sizeDelta = new Vector2(120f, 120f);
        var backImg = back.AddComponent<Image>();
        backImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/back_button.png");
        backImg.preserveAspect = true;
        var backBtn = back.AddComponent<Button>();
        backBtn.targetGraphic = backImg;
        UnityEditor.Events.UnityEventTools.AddPersistentListener(backBtn.onClick, panel.Close);

        // ── Title (top-center) ──
        var titleGo = NewUI(contentRT, "Title", out var titleRT);
        titleRT.anchorMin = new Vector2(0.5f, 1f); titleRT.anchorMax = new Vector2(0.5f, 1f);
        titleRT.pivot     = new Vector2(0.5f, 1f);
        titleRT.anchoredPosition = new Vector2(0f, -20f);
        titleRT.sizeDelta = new Vector2(900f, 90f);
        var title = titleGo.AddComponent<TextMeshProUGUI>();
        title.text = "Historial";
        title.fontSize = 60;
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(0.95f, 0.95f, 0.95f, 1f);
        title.raycastTarget = false;
        AssignTmpFont(title);

        // ── Header card with stats ──
        float headerH = 320f;
        var header = NewUI(contentRT, "Header", out var headerRT);
        headerRT.anchorMin = new Vector2(0f, 1f); headerRT.anchorMax = new Vector2(1f, 1f);
        headerRT.pivot     = new Vector2(0.5f, 1f);
        headerRT.anchoredPosition = new Vector2(0f, -140f);
        headerRT.sizeDelta = new Vector2(0f, headerH);
        var headerImg = header.AddComponent<Image>();
        // No dedicated card sprite — use the session_row_b.png as a sliced background instead.
        headerImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/session_row_b.png");
        headerImg.type = Image.Type.Sliced;
        headerImg.color = new Color(1f, 1f, 1f, 0.97f);

        // Five stat columns: streak, total, average, best, sessions
        var statBox = NewUI(headerRT, "Stats", out var statBoxRT);
        statBoxRT.anchorMin = Vector2.zero; statBoxRT.anchorMax = Vector2.one;
        statBoxRT.offsetMin = new Vector2(30f, 100f); statBoxRT.offsetMax = new Vector2(-30f, -30f);
        var hLayout = statBox.AddComponent<HorizontalLayoutGroup>();
        hLayout.spacing = 20f; hLayout.childAlignment = TextAnchor.MiddleCenter;
        hLayout.childForceExpandWidth = true; hLayout.childForceExpandHeight = true;
        hLayout.childControlWidth = true; hLayout.childControlHeight = true;

        TMP_Text streakVal   = AddStatColumn(statBoxRT, "StreakBox",   "Racha",    "racha");
        TMP_Text totalVal    = AddStatColumn(statBoxRT, "TotalBox",    "Total",    "star");
        TMP_Text averageVal  = AddStatColumn(statBoxRT, "AverageBox",  "Promedio", "clock_averag");
        TMP_Text bestVal     = AddStatColumn(statBoxRT, "BestBox",     "Mejor",    "trophy_best");
        TMP_Text sessionsVal = AddStatColumn(statBoxRT, "SessionsBox", "Sesiones", "sessions_count");

        // Rating row (icon + label) at bottom of header
        var rating = NewUI(headerRT, "Rating", out var ratingRT);
        ratingRT.anchorMin = new Vector2(0f, 0f); ratingRT.anchorMax = new Vector2(1f, 0f);
        ratingRT.pivot     = new Vector2(0.5f, 0f);
        ratingRT.anchoredPosition = new Vector2(0f, 20f);
        ratingRT.sizeDelta = new Vector2(0f, 70f);
        var ratingLayout = rating.AddComponent<HorizontalLayoutGroup>();
        ratingLayout.spacing = 18f; ratingLayout.childAlignment = TextAnchor.MiddleCenter;
        ratingLayout.childControlWidth = false; ratingLayout.childControlHeight = true;

        var ratingIconGo = NewUI(ratingRT, "RatingIcon", out var ratingIconRT);
        ratingIconRT.sizeDelta = new Vector2(70f, 70f);
        var ratingIconImg = ratingIconGo.AddComponent<Image>();
        ratingIconImg.preserveAspect = true;
        ratingIconImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/rating_good.png");

        var ratingLblGo = NewUI(ratingRT, "RatingLabel", out var ratingLblRT);
        ratingLblRT.sizeDelta = new Vector2(360f, 70f);
        var ratingLblTmp = ratingLblGo.AddComponent<TextMeshProUGUI>();
        ratingLblTmp.text = "¡Excelente!";
        ratingLblTmp.fontSize = 40;
        ratingLblTmp.fontStyle = FontStyles.Bold;
        ratingLblTmp.alignment = TextAlignmentOptions.MidlineLeft;
        ratingLblTmp.color = new Color(0.15f, 0.15f, 0.18f, 1f);
        ratingLblTmp.raycastTarget = false;
        AssignTmpFont(ratingLblTmp);

        // ── ScrollView for sessions ──
        var scroll = NewUI(contentRT, "Scroll", out var scrollRT);
        scrollRT.anchorMin = new Vector2(0f, 0f); scrollRT.anchorMax = new Vector2(1f, 1f);
        scrollRT.pivot     = new Vector2(0.5f, 0f);
        scrollRT.anchoredPosition = new Vector2(0f, 0f);
        scrollRT.sizeDelta = new Vector2(0f, -480f); // leave room for header (140 + 320 + margin)
        var sr = scroll.AddComponent<ScrollRect>();
        sr.horizontal = false; sr.vertical = true;

        var viewport = NewUI(scroll.transform, "Viewport", out var viewportRT);
        viewportRT.anchorMin = Vector2.zero; viewportRT.anchorMax = Vector2.one;
        viewportRT.offsetMin = Vector2.zero; viewportRT.offsetMax = Vector2.zero;
        viewport.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.05f);
        viewport.AddComponent<Mask>().showMaskGraphic = false;
        sr.viewport = (RectTransform)viewport.transform;

        var listContent = NewUI(viewport.transform, "Content", out var listContentRT);
        listContentRT.anchorMin = new Vector2(0f, 1f); listContentRT.anchorMax = new Vector2(1f, 1f);
        listContentRT.pivot     = new Vector2(0.5f, 1f);
        listContentRT.anchoredPosition = Vector2.zero;
        listContentRT.sizeDelta = new Vector2(0f, 0f);
        var vlg = listContent.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f; vlg.padding = new RectOffset(20, 20, 20, 20);
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        var csf = listContent.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = listContentRT;

        // ── Session row prefab (instantiated per session at runtime) ──
        var rowTemplate = BuildSessionRowTemplate(root.transform);

        // ── Empty state ──
        var empty = NewUI(scroll.transform, "EmptyState", out var emptyRT);
        emptyRT.anchorMin = new Vector2(0.5f, 0.5f); emptyRT.anchorMax = new Vector2(0.5f, 0.5f);
        emptyRT.pivot     = new Vector2(0.5f, 0.5f);
        emptyRT.sizeDelta = new Vector2(500f, 500f);
        var emptyImg = empty.AddComponent<Image>();
        emptyImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/empty_history.png");
        emptyImg.preserveAspect = true;
        empty.SetActive(false);

        // ── Wire HistoryPanel serialized fields ──
        var soPanel = new SerializedObject(panel);
        soPanel.FindProperty("panelRoot").objectReferenceValue       = root;
        soPanel.FindProperty("titleText").objectReferenceValue       = title;
        soPanel.FindProperty("streakValue").objectReferenceValue     = streakVal;
        soPanel.FindProperty("totalValue").objectReferenceValue      = totalVal;
        soPanel.FindProperty("averageValue").objectReferenceValue    = averageVal;
        soPanel.FindProperty("bestValue").objectReferenceValue       = bestVal;
        soPanel.FindProperty("sessionsValue").objectReferenceValue   = sessionsVal;
        soPanel.FindProperty("ratingIcon").objectReferenceValue      = ratingIconImg;
        soPanel.FindProperty("ratingLabel").objectReferenceValue     = ratingLblTmp;
        soPanel.FindProperty("ratingExcellent").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/rating_excellent.png");
        soPanel.FindProperty("ratingGood").objectReferenceValue      = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/rating_good.png");
        soPanel.FindProperty("ratingAverage").objectReferenceValue   = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/rating_average.png");
        soPanel.FindProperty("ratingNeedsWork").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/rating_needs_work.png");
        soPanel.FindProperty("listContent").objectReferenceValue     = listContentRT;
        soPanel.FindProperty("sessionRowPrefab").objectReferenceValue = rowTemplate;
        soPanel.FindProperty("emptyState").objectReferenceValue      = empty;
        soPanel.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false); // hidden until a card opens it
        Debug.Log("[History] HistoryPanel built and wired.");
    }

    static TMP_Text AddStatColumn(Transform parent, string name, string label, string iconName)
    {
        var col = NewUI(parent, name, out var colRT);
        var vlg = col.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f; vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

        var iconGo = NewUI(colRT, "Icon", out var iconRT);
        iconRT.sizeDelta = new Vector2(70f, 70f);
        var iconImg = iconGo.AddComponent<Image>();
        iconImg.preserveAspect = true;
        var iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/{iconName}.png");
        if (iconSprite == null) iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Menu/Assets/images/{iconName}.png");
        if (iconSprite != null) iconImg.sprite = iconSprite;
        var iconLayout = iconGo.AddComponent<LayoutElement>();
        iconLayout.preferredHeight = 70f; iconLayout.preferredWidth = 70f;

        var valueGo = NewUI(colRT, "Value", out _);
        var value = valueGo.AddComponent<TextMeshProUGUI>();
        value.text = "0";
        value.fontSize = 44;
        value.fontStyle = FontStyles.Bold;
        value.alignment = TextAlignmentOptions.Center;
        value.color = new Color(0.15f, 0.15f, 0.18f, 1f);
        value.raycastTarget = false;
        AssignTmpFont(value);

        var labelGo = NewUI(colRT, "Label", out _);
        var lbl = labelGo.AddComponent<TextMeshProUGUI>();
        lbl.text = label;
        lbl.fontSize = 22;
        lbl.alignment = TextAlignmentOptions.Center;
        lbl.color = new Color(0.4f, 0.4f, 0.45f, 1f);
        lbl.raycastTarget = false;
        AssignTmpFont(lbl);

        return value;
    }

    static GameObject BuildSessionRowTemplate(Transform parent)
    {
        var row = NewUI(parent, "SessionRowTemplate", out var rowRT);
        rowRT.sizeDelta = new Vector2(0f, 90f);
        var bg = row.AddComponent<Image>();
        bg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/session_row_b.png");
        bg.type = Image.Type.Sliced;
        bg.color = Color.white;
        var le = row.AddComponent<LayoutElement>();
        le.preferredHeight = 90f;

        var h = NewUI(row.transform, "H", out var hRT);
        hRT.anchorMin = Vector2.zero; hRT.anchorMax = Vector2.one;
        hRT.offsetMin = new Vector2(24f, 12f); hRT.offsetMax = new Vector2(-24f, -12f);
        var hl = h.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 18f; hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

        AddRowText(hRT, "Date",     "01/01/2026 00:00", 30, TextAlignmentOptions.MidlineLeft);
        AddRowText(hRT, "Score",    "0 pts",            36, TextAlignmentOptions.Center);
        AddRowText(hRT, "Duration", "0s",               30, TextAlignmentOptions.MidlineRight);

        row.SetActive(false); // template, cloned by HistoryPanel
        return row;
    }

    static void AddRowText(Transform parent, string name, string text, int size, TextAlignmentOptions align)
    {
        var go = NewUI(parent, name, out _);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.alignment = align;
        t.color = new Color(0.15f, 0.15f, 0.18f, 1f);
        t.raycastTarget = false;
        AssignTmpFont(t);
        var le = go.AddComponent<LayoutElement>();
        le.flexibleWidth = 1f;
    }

    // ── Per-card history button + status chip ──────────────────────────────

    static void WireCardsHistoryAndStatus()
    {
        var historyPanel = Object.FindObjectOfType<HistoryPanel>(true);
        if (historyPanel == null) { Debug.LogWarning("[Cards] HistoryPanel missing — skipping card wiring."); return; }

        WireCard("ARCard",    MinigameTypes.AR,        "ARGame",           historyPanel);
        WireCard("BrushCard", MinigameTypes.Cepillado, "BrushingGame",     historyPanel);
        WireCard("FlossCard", MinigameTypes.Seda,      "DentalFlossGame",  historyPanel);
    }

    static void WireCard(string cardName, string mgType, string sceneName, HistoryPanel historyPanel)
    {
        var cardGO = FindByName(cardName);
        if (cardGO == null) { Debug.LogWarning($"[Cards] {cardName} not found."); return; }

        var gcu = cardGO.GetComponent<GameCardUI>();
        if (gcu == null) gcu = cardGO.AddComponent<GameCardUI>();

        // Footer is where Play button lives; add a sibling History button next to it.
        var footer = cardGO.transform.Find("Footer");
        if (footer == null) footer = cardGO.transform;

        // History button
        Transform existingHistory = footer.Find("HistoryBtn");
        Button historyBtn;
        if (existingHistory != null)
        {
            historyBtn = existingHistory.GetComponent<Button>();
        }
        else
        {
            var btnGo = NewUI(footer, "HistoryBtn", out var btnRT);
            btnRT.anchorMin = new Vector2(1f, 0f); btnRT.anchorMax = new Vector2(1f, 0f);
            btnRT.pivot     = new Vector2(1f, 0f);
            btnRT.anchoredPosition = new Vector2(-20f, 20f);
            btnRT.sizeDelta = new Vector2(110f, 110f);
            var btnImg = btnGo.AddComponent<Image>();
            btnImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/card_history_button.png");
            btnImg.preserveAspect = true;
            historyBtn = btnGo.AddComponent<Button>();
            historyBtn.targetGraphic = btnImg;
        }

        // Status chip area (above the play button)
        Transform existingChip = cardGO.transform.Find("StatusChip");
        GameObject chip;
        if (existingChip != null) chip = existingChip.gameObject;
        else
        {
            chip = NewUI(cardGO.transform, "StatusChip", out var chipRT);
            chipRT.anchorMin = new Vector2(0f, 0f); chipRT.anchorMax = new Vector2(1f, 0f);
            chipRT.pivot     = new Vector2(0.5f, 0f);
            chipRT.anchoredPosition = new Vector2(0f, 180f);
            chipRT.sizeDelta = new Vector2(-40f, 90f);

            var chipImg = chip.AddComponent<Image>();
            chipImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{V2_FOLDER}/card_status_chip_bg.png");
            chipImg.type = Image.Type.Sliced;
            chipImg.color = Color.white;

            // Inner horizontal layout: streak icon + value, score icon + value, message
            var row = NewUI(chip.transform, "Row", out var rowRT);
            rowRT.anchorMin = Vector2.zero; rowRT.anchorMax = Vector2.one;
            rowRT.offsetMin = new Vector2(20f, 6f); rowRT.offsetMax = new Vector2(-20f, -6f);
            var hl = row.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 12f; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;

            AddIconValuePair(rowRT, "StreakCell", $"{V2_FOLDER}/card_streak_icon.png", "StreakValue");
            AddIconValuePair(rowRT, "ScoreCell",  $"{V2_FOLDER}/card_score_icon.png",  "ScoreValue");

            var msgGo = NewUI(rowRT, "Message", out _);
            var msg = msgGo.AddComponent<TextMeshProUGUI>();
            msg.text = "¡Vamos a jugar!";
            msg.fontSize = 24;
            msg.alignment = TextAlignmentOptions.MidlineLeft;
            msg.color = new Color(0.2f, 0.2f, 0.22f, 1f);
            msg.enableAutoSizing = true; msg.fontSizeMin = 16; msg.fontSizeMax = 26;
            msg.raycastTarget = false;
            AssignTmpFont(msg);
            var msgLe = msgGo.AddComponent<LayoutElement>();
            msgLe.flexibleWidth = 2f;
        }

        // Add the GameCardStatus component
        var status = cardGO.GetComponent<GameCardStatus>();
        if (status == null) status = cardGO.AddComponent<GameCardStatus>();
        var statusSo = new SerializedObject(status);
        statusSo.FindProperty("minigameType").stringValue = mgType;
        // Resolve the value labels by name inside the chip.
        statusSo.FindProperty("streakText").objectReferenceValue = chip.transform.Find("Row/StreakCell/StreakValue")?.GetComponent<TextMeshProUGUI>();
        statusSo.FindProperty("bestScoreText").objectReferenceValue = chip.transform.Find("Row/ScoreCell/ScoreValue")?.GetComponent<TextMeshProUGUI>();
        statusSo.FindProperty("statusMessage").objectReferenceValue = chip.transform.Find("Row/Message")?.GetComponent<TextMeshProUGUI>();
        statusSo.ApplyModifiedPropertiesWithoutUndo();

        // Wire GameCardUI references
        var gcuSo = new SerializedObject(gcu);
        gcuSo.FindProperty("sceneName").stringValue = sceneName;
        gcuSo.FindProperty("historyButton").objectReferenceValue = historyBtn;
        gcuSo.FindProperty("historyPanel").objectReferenceValue  = historyPanel;
        gcuSo.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log($"[Cards] {cardName}: history button + status chip + GameCardStatus wired.");
    }

    static void AddIconValuePair(Transform parent, string cellName, string iconPath, string valueName)
    {
        var cell = NewUI(parent, cellName, out _);
        var hl = cell.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 6f; hl.childAlignment = TextAnchor.MiddleCenter;
        hl.childForceExpandWidth = false; hl.childForceExpandHeight = true;

        var iconGo = NewUI(cell.transform, "Icon", out var iconRT);
        iconRT.sizeDelta = new Vector2(40f, 40f);
        var iconImg = iconGo.AddComponent<Image>();
        iconImg.preserveAspect = true;
        var spr = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        if (spr != null) iconImg.sprite = spr;
        var iconLe = iconGo.AddComponent<LayoutElement>();
        iconLe.preferredHeight = 40f; iconLe.preferredWidth = 40f;

        var valueGo = NewUI(cell.transform, valueName, out _);
        var v = valueGo.AddComponent<TextMeshProUGUI>();
        v.text = "0";
        v.fontSize = 28;
        v.fontStyle = FontStyles.Bold;
        v.color = new Color(0.15f, 0.15f, 0.18f, 1f);
        v.raycastTarget = false;
        v.alignment = TextAlignmentOptions.MidlineLeft;
        AssignTmpFont(v);
        var vLe = valueGo.AddComponent<LayoutElement>();
        vLe.preferredWidth = 50f;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    static GameObject NewUI(Transform parent, string name, out RectTransform rt)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        rt = (RectTransform)go.transform;
        return go;
    }

    static GameObject FindByName(string name)
    {
        var all = Object.FindObjectsOfType<RectTransform>(true);
        foreach (var rt in all)
            if (rt.name == name) return rt.gameObject;
        return null;
    }

    static void AssignTmpFont(TMP_Text tmp)
    {
        var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (f != null) tmp.font = f;
    }
}
