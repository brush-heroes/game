using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Slices each mouthv2 sprite sheet into its constituent frames (grid-based) and rewires
/// the brushingFrames[] arrays of BrushingGuideUI and ZoneNotificationUI so the brushing
/// animation actually plays the whole sequence instead of a single static frame.
///
/// Per-file grid sizes were determined by visual inspection of each sheet. Empty cells
/// in the last rows of some sheets are sliced as empty sprites; the SpriteAnimator will
/// just render them blank — re-run with a smaller grid if you trim those out later.
///
/// Run from: Tools ▶ AR Game ▶ Slice MouthV2 sprite sheets
/// </summary>
public static class ARGameSliceMouthV2Sprites
{
    const string SPRITES_FOLDER = "Assets/MiniGames/ARGame/Assets/mouthv2/sprites";
    const string AR_SCENE       = "Assets/MiniGames/ARGame/Scenes/ARGame.unity";

    // Grid layout per sprite sheet, in (columns, rows). Cell size is computed by dividing
    // the texture dimensions by these counts.
    static readonly Dictionary<string, (int cols, int rows)> SliceConfig =
        new Dictionary<string, (int, int)>
    {
        {"bottom_exterior_left",  (6, 5)},
        {"bottom_exterior_right", (6, 6)},
        {"bottom_interior_left",  (6, 5)},
        {"bottom_interior_right", (6, 5)},
        {"surface_bottom",        (6, 5)},
        {"surface_top",           (7, 6)},
        {"tongue",                (5, 5)},
        {"upper_exterior_left",   (6, 5)},
        {"upper_exterior_right",  (6, 6)},
        {"upper_interior_left",   (6, 5)},
        {"upper_interior_right",  (6, 6)},
    };

    // Mapping zone → sprite sheet file. Same as in ARGameMouthV2Setup so the animation
    // matches the correct zone.
    static readonly Dictionary<MouthZone, string> ZoneToSheet = new Dictionary<MouthZone, string>
    {
        {MouthZone.LowerExteriorLeft,  "bottom_exterior_left"},
        {MouthZone.LowerExteriorRight, "bottom_exterior_right"},
        {MouthZone.UpperExteriorLeft,  "upper_exterior_left"},
        {MouthZone.UpperExteriorRight, "upper_exterior_right"},
        {MouthZone.LowerInteriorLeft,  "bottom_interior_left"},
        {MouthZone.LowerInteriorRight, "bottom_interior_right"},
        {MouthZone.UpperInteriorLeft,  "upper_interior_left"},
        {MouthZone.UpperInteriorRight, "upper_interior_right"},
        {MouthZone.LowerSurface,       "surface_bottom"},
        {MouthZone.UpperSurface,       "surface_top"},
        {MouthZone.Tongue,             "tongue"},
    };

    [MenuItem("Tools/AR Game/Slice MouthV2 sprite sheets")]
    public static void Run()
    {
        SliceAll();
        RewireBrushingFrames();
        Debug.Log("[ARGameSliceMouthV2Sprites] Done.");
    }

    // ───────────────────────────────────────────────────────────────────────
    // Slice each sheet into a grid of sub-sprites.
    // ───────────────────────────────────────────────────────────────────────

    static void SliceAll()
    {
        foreach (var (baseName, cfg) in SliceConfig.Select(kvp => (kvp.Key, kvp.Value)))
        {
            string assetPath = $"{SPRITES_FOLDER}/{baseName}.png";
            if (!File.Exists(assetPath))
            {
                Debug.LogWarning($"[Slice] Not found: {assetPath}");
                continue;
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) { Debug.LogWarning($"[Slice] No importer for {assetPath}"); continue; }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex == null) { Debug.LogWarning($"[Slice] Could not load {assetPath}"); continue; }
            int w = tex.width;
            int h = tex.height;
            int cellW = w / cfg.cols;
            int cellH = h / cfg.rows;

            importer.textureType      = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.isReadable       = false;

            var rects = new List<SpriteMetaData>(cfg.cols * cfg.rows);
            // Sprite rect y is bottom-left in texture pixels. Iterate in reading order
            // (top-left → bottom-right) so the resulting frame names match playback order.
            for (int row = 0; row < cfg.rows; row++)
            {
                for (int col = 0; col < cfg.cols; col++)
                {
                    int x = col * cellW;
                    int y = (cfg.rows - 1 - row) * cellH; // bottom-left of cell
                    int idx = row * cfg.cols + col;
                    rects.Add(new SpriteMetaData
                    {
                        name      = $"{baseName}_{idx:D2}",
                        rect      = new Rect(x, y, cellW, cellH),
                        alignment = (int)SpriteAlignment.Center,
                        pivot     = new Vector2(0.5f, 0.5f),
                        border    = Vector4.zero
                    });
                }
            }
            importer.spritesheet = rects.ToArray();
            importer.SaveAndReimport();

            Debug.Log($"[Slice] {baseName}: {cfg.cols}×{cfg.rows} = {rects.Count} sprites (cell {cellW}×{cellH}).");
        }
    }

    // ───────────────────────────────────────────────────────────────────────
    // Rewire brushingFrames[] of both UI components to use ALL sliced frames.
    // ───────────────────────────────────────────────────────────────────────

    static void RewireBrushingFrames()
    {
        var scene = EditorSceneManager.OpenScene(AR_SCENE);

        // Load all sub-sprites per sheet.
        var framesPerZone = new Dictionary<MouthZone, Sprite[]>();
        foreach (var kvp in ZoneToSheet)
        {
            string assetPath = $"{SPRITES_FOLDER}/{kvp.Value}.png";
            // LoadAllAssetsAtPath returns the parent texture + all sub-sprites; filter sprites.
            Sprite[] subSprites = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => SubSpriteIndex(s.name))
                .ToArray();
            framesPerZone[kvp.Key] = subSprites;
            Debug.Log($"[Wire] {kvp.Key}: {subSprites.Length} animation frames loaded.");
        }

        RewireOn<BrushingGuideUI>(framesPerZone, "BrushingGuideUI");
        RewireOn<ZoneNotificationUI>(framesPerZone, "ZoneNotificationUI");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    /// <summary>Parses the trailing index from sub-sprite names like "tongue_07".</summary>
    static int SubSpriteIndex(string subSpriteName)
    {
        int us = subSpriteName.LastIndexOf('_');
        if (us < 0 || us == subSpriteName.Length - 1) return 0;
        return int.TryParse(subSpriteName.Substring(us + 1), out int n) ? n : 0;
    }

    static void RewireOn<T>(Dictionary<MouthZone, Sprite[]> framesPerZone, string label) where T : Component
    {
        T comp = Object.FindObjectOfType<T>(true);
        if (comp == null) { Debug.LogWarning($"[Wire] {label} not found."); return; }

        var so = new SerializedObject(comp);
        var arr = so.FindProperty("zoneGuideData");
        if (arr == null || !arr.isArray) { Debug.LogWarning($"[Wire] {label}.zoneGuideData not found."); return; }

        for (int i = 0; i < arr.arraySize; i++)
        {
            SerializedProperty el = arr.GetArrayElementAtIndex(i);
            int zoneIdx = el.FindPropertyRelative("zone").enumValueIndex;
            MouthZone zone = (MouthZone)zoneIdx;

            if (!framesPerZone.TryGetValue(zone, out Sprite[] frames) || frames == null || frames.Length == 0)
                continue;

            SerializedProperty framesArr = el.FindPropertyRelative("brushingFrames");
            framesArr.arraySize = frames.Length;
            for (int j = 0; j < frames.Length; j++)
                framesArr.GetArrayElementAtIndex(j).objectReferenceValue = frames[j];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"[Wire] {label}.zoneGuideData updated with animation frames per zone.");
    }
}
