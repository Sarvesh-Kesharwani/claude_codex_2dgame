using UnityEngine;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using System.Collections.Generic;
using System.Linq;

public class CharacterPrefabBuilder
{
    const string TEXTURE_PATH = "Assets/Art/Characters/char2_v1.png";
    const string PREFAB_PATH  = "Assets/Prefabs/Character.prefab";

    [MenuItem("Tools/Build Character Prefab")]
    public static void Build()
    {
        if (!SliceSprites()) return;
        AssetDatabase.Refresh();
        BuildPrefab();
    }

    // ── Step 1: Slice ────────────────────────────────────────────────────────

    static bool SliceSprites()
    {
        var importer = AssetImporter.GetAtPath(TEXTURE_PATH) as TextureImporter;
        if (importer == null) { Debug.LogError("Texture not found: " + TEXTURE_PATH); return false; }

        // Make readable so we can pixel-scan it
        importer.textureType        = TextureImporterType.Sprite;
        importer.spriteImportMode   = SpriteImportMode.Multiple;
        importer.filterMode         = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.isReadable         = true;
        importer.SaveAndReimport();

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TEXTURE_PATH);

        var rawRects = FindOpaqueRegions(tex, minAlpha: 10, minSize: 20, mergePad: 8);
        var spriteRects = AssignNames(rawRects, tex.height);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();
        dp.SetSpriteRects(spriteRects.ToArray());
        dp.Apply();
        importer.SaveAndReimport();

        Debug.Log($"[CharacterPrefabBuilder] Sliced into {spriteRects.Count} parts.");
        return true;
    }

    // BFS flood-fill to find bounding boxes of all opaque islands
    static List<Rect> FindOpaqueRegions(Texture2D tex, byte minAlpha, int minSize, float mergePad)
    {
        int w = tex.width, h = tex.height;
        var px      = tex.GetPixels32();
        var visited = new bool[w * h];
        var rects   = new List<Rect>();

        for (int i = 0; i < px.Length; i++)
        {
            if (visited[i] || px[i].a < minAlpha) continue;

            // BFS from this seed pixel
            var queue = new Queue<int>();
            queue.Enqueue(i);
            visited[i] = true;

            int x0 = i % w, y0 = i / w;
            int x1 = x0,    y1 = y0;

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int cx = cur % w, cy = cur / w;

                if (cx < x0) x0 = cx; else if (cx > x1) x1 = cx;
                if (cy < y0) y0 = cy; else if (cy > y1) y1 = cy;

                // 4-connected neighbours, guarded against row-wrap
                if (cx > 0)   TryEnqueue(cur - 1);
                if (cx < w-1) TryEnqueue(cur + 1);
                if (cy > 0)   TryEnqueue(cur - w);
                if (cy < h-1) TryEnqueue(cur + w);
            }

            int rw = x1 - x0 + 1, rh = y1 - y0 + 1;
            if (rw >= minSize && rh >= minSize)
                rects.Add(new Rect(x0, y0, rw, rh));

            void TryEnqueue(int n)
            {
                if (!visited[n] && px[n].a >= minAlpha)
                { visited[n] = true; queue.Enqueue(n); }
            }
        }

        return MergeClose(rects, mergePad);
    }

    // Merge rects that are within 'pad' pixels of each other
    static List<Rect> MergeClose(List<Rect> rects, float pad)
    {
        bool merged = true;
        while (merged)
        {
            merged = false;
            for (int i = 0; i < rects.Count && !merged; i++)
            for (int j = i + 1; j < rects.Count && !merged; j++)
            {
                var a = Expand(rects[i], pad);
                var b = Expand(rects[j], pad);
                if (!a.Overlaps(b)) continue;

                rects[i] = Union(rects[i], rects[j]);
                rects.RemoveAt(j);
                merged = true;
            }
        }
        return rects;
    }

    static Rect Expand(Rect r, float p) =>
        new Rect(r.x - p, r.y - p, r.width + p * 2, r.height + p * 2);

    static Rect Union(Rect a, Rect b)
    {
        float x = Mathf.Min(a.xMin, b.xMin), y = Mathf.Min(a.yMin, b.yMin);
        return new Rect(x, y, Mathf.Max(a.xMax, b.xMax) - x, Mathf.Max(a.yMax, b.yMax) - y);
    }

    // Sort top→bottom, left→right and assign body-part names
    static List<SpriteRect> AssignNames(List<Rect> rects, int texHeight)
    {
        // Unity sprite Y is from bottom; our BFS Y is from bottom too (GetPixels32 row 0 = bottom)
        // Sort: highest Y first (top of image), then left to right
        var sorted = rects
            .OrderByDescending(r => r.yMin + r.height * 0.5f)
            .ThenBy(r => r.xMin)
            .ToList();

        // Named slots matched by expected layout row-by-row
        // Row 0 (top):   Head, Body
        // Row 1:         ArmLeft_Upper, ArmRight_Upper, (small belt snippet)
        // Row 2:         ForearmLeft, HandLeft, HandRight, ForearmRight
        // Row 3:         LegLeft, Waist, LegRight
        // Row 4 (bot):   BootLeft, FootLeft, BootRight, FootRight
        string[] names =
        {
            "Head", "Body",
            "ArmLeft_Upper", "ArmRight_Upper", "Belt",
            "ForearmLeft", "HandLeft", "HandRight", "ForearmRight",
            "LegLeft", "Waist", "LegRight",
            "BootLeft", "FootLeft", "BootRight", "FootRight"
        };

        var result = new List<SpriteRect>();
        for (int i = 0; i < sorted.Count; i++)
        {
            result.Add(new SpriteRect
            {
                name      = i < names.Length ? names[i] : $"Part_{i}",
                rect      = sorted[i],
                pivot     = new Vector2(0.5f, 0.5f),
                alignment = SpriteAlignment.Center,
                spriteID  = GUID.Generate()
            });
        }
        return result;
    }

    // ── Step 2: Build Prefab ─────────────────────────────────────────────────

    static void BuildPrefab()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        var allSprites = AssetDatabase.LoadAllAssetsAtPath(TEXTURE_PATH)
            .OfType<Sprite>()
            .ToDictionary(s => s.name);

        if (allSprites.Count == 0)
        {
            Debug.LogError("[CharacterPrefabBuilder] No sprites found after slicing.");
            return;
        }

        // ── Root ──
        var root = new GameObject("Character");
        var rb   = root.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale   = 0f; // top-down — no gravity
        var col = root.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(0.6f, 1.2f);

        // ── Hierarchy ──
        //   Character
        //   ├─ Body
        //   │   ├─ Head
        //   │   ├─ Belt
        //   │   ├─ Arms
        //   │   │   ├─ ArmLeft_Upper
        //   │   │   │   └─ ForearmLeft
        //   │   │   │       └─ HandLeft
        //   │   │   └─ ArmRight_Upper
        //   │   │       └─ ForearmRight
        //   │   │           └─ HandRight
        //   │   └─ Legs
        //   │       ├─ LegLeft
        //   │       │   └─ BootLeft
        //   │       │       └─ FootLeft
        //   │       └─ LegRight
        //   │           └─ BootRight
        //   │               └─ FootRight

        var tfBody         = MakePart("Body",           root.transform,       allSprites, sortOrder: 2);
        var tfHead         = MakePart("Head",           tfBody,               allSprites, sortOrder: 5);
        var tfBelt         = MakePart("Belt",           tfBody,               allSprites, sortOrder: 3);

        var tfArms         = MakeEmpty("Arms",          tfBody);
        var tfArmL         = MakePart("ArmLeft_Upper",  tfArms,               allSprites, sortOrder: 1);
        var tfForearmL     = MakePart("ForearmLeft",    tfArmL,               allSprites, sortOrder: 1);
        var tfHandL        = MakePart("HandLeft",       tfForearmL,           allSprites, sortOrder: 1);
        var tfArmR         = MakePart("ArmRight_Upper", tfArms,               allSprites, sortOrder: 1);
        var tfForearmR     = MakePart("ForearmRight",   tfArmR,               allSprites, sortOrder: 1);
        var tfHandR        = MakePart("HandRight",      tfForearmR,           allSprites, sortOrder: 1);

        var tfLegs         = MakeEmpty("Legs",          tfBody);
        var tfLegL         = MakePart("LegLeft",        tfLegs,               allSprites, sortOrder: 0);
        var tfBootL        = MakePart("BootLeft",       tfLegL,               allSprites, sortOrder: 0);
        var tfFootL        = MakePart("FootLeft",       tfBootL,              allSprites, sortOrder: 0);
        var tfLegR         = MakePart("LegRight",       tfLegs,               allSprites, sortOrder: 0);
        var tfBootR        = MakePart("BootRight",      tfLegR,               allSprites, sortOrder: 0);
        var tfFootR        = MakePart("FootRight",      tfBootR,              allSprites, sortOrder: 0);

        PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        Object.DestroyImmediate(root);

        AssetDatabase.Refresh();
        Debug.Log($"[CharacterPrefabBuilder] Prefab saved to {PREFAB_PATH}");
    }

    static Transform MakeEmpty(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static Transform MakePart(string name, Transform parent,
        Dictionary<string, Sprite> sprites, int sortOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        if (sprites.TryGetValue(name, out var sprite))
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite       = sprite;
            sr.sortingOrder = sortOrder;
        }
        else
        {
            Debug.LogWarning($"[CharacterPrefabBuilder] Sprite '{name}' not found — empty GameObject created.");
        }

        return go.transform;
    }
}
