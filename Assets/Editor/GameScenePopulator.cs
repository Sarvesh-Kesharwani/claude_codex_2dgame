using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

public class GameScenePopulator
{
    // Tile dimensions at scale 0.5 (original sprite is 5.12 x 3.41 units at 100 PPU)
    const float TileWidth  = 2.56f;
    const float TileHeight = 1.705f;

    [MenuItem("Tools/Populate Game Scene with char1_v4 Tiles")]
    public static void PopulateGameScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity", OpenSceneMode.Single);

        // Load all sprites from the sheet
        var allAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Environment/char1_v4.png");
        var sprites = new List<Sprite>();
        foreach (var asset in allAssets)
            if (asset is Sprite s) sprites.Add(s);

        if (sprites.Count == 0)
        {
            Debug.LogError("No sprites found in char1_v4.png – check the import settings.");
            return;
        }

        // Remove old environment root if it exists
        var old = GameObject.Find("TileEnvironment");
        if (old != null) GameObject.DestroyImmediate(old);

        var root = new GameObject("TileEnvironment");

        // ── Layout ──────────────────────────────────────────────────────────
        // Camera orthographic size = 5  →  view is 10 units tall, ~17.8 wide (16:9)
        // 7 cols × 6 rows of 2.56×1.705 tiles ≈ 17.92 × 10.23  →  fills the view
        int cols = 7, rows = 6;
        float startX = -(cols - 1) * TileWidth  / 2f;
        float startY = -(rows - 1) * TileHeight / 2f;

        // Cyclic offset pattern so adjacent tiles never repeat the same sprite
        // Row 0 = bottom (ground-level), row 5 = top (sky)
        int[,] pattern = {
            { 4, 5, 4, 5, 4, 5, 4 },   // row 0 – ground strip  (sprites 4 & 5)
            { 2, 3, 2, 3, 2, 3, 2 },   // row 1 – mid-low       (sprites 2 & 3)
            { 0, 1, 0, 1, 0, 1, 0 },   // row 2 – mid           (sprites 0 & 1)
            { 2, 3, 4, 5, 0, 1, 2 },   // row 3 – mixed band
            { 1, 0, 3, 2, 5, 4, 1 },   // row 4 – mixed band flipped
            { 0, 1, 0, 1, 0, 1, 0 },   // row 5 – sky strip     (sprites 0 & 1)
        };

        for (int row = 0; row < rows; row++)
        {
            // Foreground rows rendered on top
            int sortOrder = row;

            for (int col = 0; col < cols; col++)
            {
                int idx = pattern[row, col] % sprites.Count;

                var tile = new GameObject($"Tile_{row}_{col}");
                tile.transform.SetParent(root.transform);
                tile.transform.localPosition = new Vector3(
                    startX + col * TileWidth,
                    startY + row * TileHeight,
                    0f);
                tile.transform.localScale = Vector3.one * 0.5f;

                var sr = tile.AddComponent<SpriteRenderer>();
                sr.sprite       = sprites[idx];
                sr.sortingOrder = sortOrder;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[GameScenePopulator] Placed {rows * cols} tiles ({sprites.Count} unique sprites) in GameScene.");
    }
}
