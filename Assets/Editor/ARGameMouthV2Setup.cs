using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-shot setup for the 11-zone refactor of the AR Game:
///   1. Re-imports the PNGs in Assets/MiniGames/ARGame/Assets/mouthv2/ (and its sprites/ subfolder)
///      as Sprite (2D and UI), so they can be assigned to UI Images.
///   2. Wires the 20 reference Transforms of MouthZoneManager (inside FacePrefab.prefab).
///   3. Populates the zoneGuideData arrays of BrushingGuideUI and ZoneNotificationUI in the
///      ARGame scene with the 11 new (zone → sign sprite, brushing sprite) entries.
///   4. Adds the 5 missing dots to the ZoneDotsPanel so ZoneProgressUI has 11 dots.
///
/// Run via: Tools ▶ AR Game ▶ Setup MouthV2 (11 zones).
/// Idempotent: re-running re-asserts the wiring without duplicating UI elements.
/// </summary>
public static class ARGameMouthV2Setup
{
    const string SIGNS_FOLDER    = "Assets/MiniGames/ARGame/Assets/mouthv2";
    const string SPRITES_FOLDER  = "Assets/MiniGames/ARGame/Assets/mouthv2/sprites";
    const string FACE_PREFAB     = "Assets/MiniGames/ARGame/Prefabs/FacePrefab.prefab";
    const string AR_SCENE        = "Assets/MiniGames/ARGame/Scenes/ARGame.unity";

    [MenuItem("Tools/AR Game/Setup MouthV2 (11 zones)")]
    public static void Run()
    {
        ConvertTexturesToSprites();
        WireMouthZoneManager();
        WireZoneGuideDataAndDots();
        Debug.Log("[ARGameMouthV2Setup] Done.");
    }

    // ───────────────────────────────────────────────────────────────────────
    // 1. Re-import PNGs as Sprite
    // ───────────────────────────────────────────────────────────────────────

    static void ConvertTexturesToSprites()
    {
        ConvertFolder(SIGNS_FOLDER);
        ConvertFolder(SPRITES_FOLDER);
    }

    static void ConvertFolder(string folder)
    {
        if (!Directory.Exists(folder))
        {
            Debug.LogWarning($"[ARGameMouthV2Setup] Folder not found: {folder}");
            return;
        }

        int changed = 0;
        foreach (string file in Directory.GetFiles(folder, "*.png", SearchOption.TopDirectoryOnly))
        {
            string assetPath = file.Replace('\\', '/');
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) continue;

            bool needsChange = importer.textureType != TextureImporterType.Sprite
                            || importer.spriteImportMode != SpriteImportMode.Single;
            if (!needsChange) continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
            changed++;
        }
        Debug.Log($"[ARGameMouthV2Setup] {folder}: re-imported {changed} PNG(s) as Sprite.");
    }

    // ───────────────────────────────────────────────────────────────────────
    // 2. Wire MouthZoneManager inside FacePrefab
    // ───────────────────────────────────────────────────────────────────────

    static void WireMouthZoneManager()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(FACE_PREFAB);
        if (prefabRoot == null)
        {
            Debug.LogError($"[ARGameMouthV2Setup] Could not load {FACE_PREFAB}");
            return;
        }

        try
        {
            // Find MouthZones container.
            Transform mouthZones = FindDescendant(prefabRoot.transform, "MouthZones");
            if (mouthZones == null)
            {
                Debug.LogError("[ARGameMouthV2Setup] MouthZones GameObject not found in FacePrefab.");
                return;
            }

            // The MouthZoneManager may live on Face or MouthZones; look in the whole prefab.
            MouthZoneManager mzm = prefabRoot.GetComponentInChildren<MouthZoneManager>(true);
            bool createdManager = false;
            if (mzm == null)
            {
                mzm = mouthZones.gameObject.AddComponent<MouthZoneManager>();
                createdManager = true;
            }

            var fields = new (string field, string childName)[]
            {
                ("upperLeft",              "UpperLeft"),
                ("upperRight",             "UpperRight"),
                ("upperFrontLeft",         "UpperFrontLeft"),
                ("upperFrontRight",        "UpperFrontRight"),
                ("lowerLeft",              "LowerLeft"),
                ("lowerRight",             "LowerRight"),
                ("lowerFrontLeft",         "LowerFrontLeft"),
                ("lowerFrontRight",        "LowerFrontRight"),
                ("upperLeftSurface",       "UpperLeftSurface"),
                ("upperRightSurface",      "UpperRightSurface"),
                ("upperFrontLeftSurface",  "UpperFrontLeftSurface"),
                ("upperFrontRightSurface", "UpperFrontRightSurface"),
                ("lowerLeftSurface",       "LowerLeftSurface"),
                ("lowerRightSurface",      "LowerRightSurface"),
                ("lowerFrontLeftSurface",  "LowerFrontLeftSurface"),
                ("lowerFrontRightSurface", "LowerFrontRightSurface"),
                ("tongue1", "tongue1"),
                ("tongue2", "tongue2"),
                ("tongue3", "tongue3"),
                ("tongue4", "tongue4"),
            };

            int assigned = 0;
            foreach (var (field, childName) in fields)
            {
                Transform t = FindDescendant(mouthZones, childName);
                if (t == null)
                {
                    Debug.LogWarning($"[ARGameMouthV2Setup] Reference point '{childName}' not found inside MouthZones.");
                    continue;
                }
                if (SetPrivateField(mzm, field, t))
                    assigned++;
            }
            Debug.Log($"[ARGameMouthV2Setup] MouthZoneManager wired: {assigned}/{fields.Length} fields (created new component: {createdManager}).");

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, FACE_PREFAB);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    static Transform FindDescendant(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform r = FindDescendant(root.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static bool SetPrivateField(object target, string fieldName, object value)
    {
        FieldInfo f = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (f == null) return false;
        f.SetValue(target, value);
        return true;
    }

    // ───────────────────────────────────────────────────────────────────────
    // 3. Wire ZoneGuideData arrays + add the 5 missing dots
    // ───────────────────────────────────────────────────────────────────────

    /// <summary>Mapping zone → (sign sprite filename, brushing sprite filename).</summary>
    static readonly (MouthZone zone, string sign, string sprite)[] ZoneAssets = new (MouthZone, string, string)[]
    {
        (MouthZone.LowerExteriorLeft,  "bottom_exterior_left.png",  "bottom_exterior_left.png"),
        (MouthZone.LowerExteriorRight, "bottom_exterior_right.png", "bottom_exterior_right.png"),
        (MouthZone.UpperExteriorLeft,  "upper_exterior_left.png",   "upper_exterior_left.png"),
        (MouthZone.UpperExteriorRight, "upper_exterior_right.png",  "upper_exterior_right.png"),
        (MouthZone.LowerInteriorLeft,  "bottom_interior_left.png",  "bottom_interior_left.png"),
        (MouthZone.LowerInteriorRight, "bottom_interior_right.png", "bottom_interior_right.png"),
        (MouthZone.UpperInteriorLeft,  "upper_interior_left.png",   "upper_interior_left.png"),
        (MouthZone.UpperInteriorRight, "upper_interior_right.png",  "upper_interior_right.png"),
        // Note: sign uses "bottom_surface" / "top_surface" while sprite uses "surface_bottom" / "surface_top".
        (MouthZone.LowerSurface,       "bottom_surface.png",        "surface_bottom.png"),
        (MouthZone.UpperSurface,       "top_surface.png",           "surface_top.png"),
        (MouthZone.Tongue,             "tongue.png",                "tongue.png"),
    };

    static void WireZoneGuideDataAndDots()
    {
        var scene = EditorSceneManager.OpenScene(AR_SCENE);

        // Load sign + sprite for each zone once.
        var signs = new Dictionary<MouthZone, Sprite>();
        var sprites = new Dictionary<MouthZone, Sprite>();
        foreach (var (zone, signFile, spriteFile) in ZoneAssets)
        {
            signs[zone]   = AssetDatabase.LoadAssetAtPath<Sprite>($"{SIGNS_FOLDER}/{signFile}");
            sprites[zone] = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_FOLDER}/{spriteFile}");
            if (signs[zone]   == null) Debug.LogWarning($"[ARGameMouthV2Setup] Sign sprite missing: {signFile}");
            if (sprites[zone] == null) Debug.LogWarning($"[ARGameMouthV2Setup] Brushing sprite missing: {spriteFile}");
        }

        WireZoneGuideArray<BrushingGuideUI>("zoneGuideData", signs, sprites, "BrushingGuideUI");
        WireZoneGuideArray<ZoneNotificationUI>("zoneGuideData", signs, sprites, "ZoneNotificationUI");

        AddMissingZoneDots();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void WireZoneGuideArray<T>(string fieldName,
        Dictionary<MouthZone, Sprite> signs,
        Dictionary<MouthZone, Sprite> sprites,
        string componentLabel) where T : Component
    {
        T comp = Object.FindObjectOfType<T>(true);
        if (comp == null)
        {
            Debug.LogWarning($"[ARGameMouthV2Setup] {componentLabel} not found in scene.");
            return;
        }

        var so = new SerializedObject(comp);
        var arr = so.FindProperty(fieldName);
        if (arr == null || !arr.isArray)
        {
            Debug.LogWarning($"[ARGameMouthV2Setup] {componentLabel}.{fieldName} not found.");
            return;
        }

        arr.arraySize = ZoneAssets.Length;
        for (int i = 0; i < ZoneAssets.Length; i++)
        {
            MouthZone zone = ZoneAssets[i].zone;
            SerializedProperty el = arr.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("zone").enumValueIndex = (int)zone;
            el.FindPropertyRelative("zoneIndicator").objectReferenceValue =
                signs.TryGetValue(zone, out Sprite s) ? s : null;

            SerializedProperty framesArr = el.FindPropertyRelative("brushingFrames");
            framesArr.arraySize = 1;
            framesArr.GetArrayElementAtIndex(0).objectReferenceValue =
                sprites.TryGetValue(zone, out Sprite spr) ? spr : null;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"[ARGameMouthV2Setup] {componentLabel}.{fieldName} wired with {ZoneAssets.Length} entries.");
    }

    static void AddMissingZoneDots()
    {
        var zpUI = Object.FindObjectOfType<ZoneProgressUI>(true);
        if (zpUI == null)
        {
            Debug.LogWarning("[ARGameMouthV2Setup] ZoneProgressUI not found.");
            return;
        }

        Transform panel = zpUI.transform; // assumes ZoneProgressUI sits on ZoneDotsPanel
        Transform existingDot = FindDotChild(panel);
        if (existingDot == null)
        {
            // Look in children — some scenes have the script above and dots below.
            existingDot = panel.GetComponentsInChildren<Image>(true)[0]?.transform;
        }
        if (existingDot == null)
        {
            Debug.LogWarning("[ARGameMouthV2Setup] No existing Dot child found to clone.");
            return;
        }

        // Count current dots named Dot* (or similar).
        var existing = new List<Image>();
        foreach (Transform child in panel)
        {
            Image img = child.GetComponent<Image>();
            if (img != null) existing.Add(img);
        }

        const int target = 11;
        while (existing.Count < target)
        {
            GameObject clone = Object.Instantiate(existingDot.gameObject, existingDot.parent);
            clone.name = $"Dot{existing.Count}";
            existing.Add(clone.GetComponent<Image>());
        }

        // Wire the dots[] array on ZoneProgressUI.
        var so = new SerializedObject(zpUI);
        var arr = so.FindProperty("dots");
        if (arr != null && arr.isArray)
        {
            arr.arraySize = existing.Count;
            for (int i = 0; i < existing.Count; i++)
                arr.GetArrayElementAtIndex(i).objectReferenceValue = existing[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Debug.Log($"[ARGameMouthV2Setup] ZoneProgressUI has {existing.Count} dots wired.");
    }

    static Transform FindDotChild(Transform panel)
    {
        // Prefer a child literally named Dot0 (the template style), else first child with Image.
        Transform t = panel.Find("Dot0");
        if (t != null) return t;
        for (int i = 0; i < panel.childCount; i++)
        {
            Transform c = panel.GetChild(i);
            if (c.GetComponent<Image>() != null) return c;
        }
        return null;
    }
}
