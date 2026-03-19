using UnityEngine;
using UnityEditor;

public class AssetReorganizer
{
    [MenuItem("Tools/Reorganize Assets")]
    public static void Reorganize()
    {
        // Create folders
        CreateFolder("Assets", "Animations");
        CreateFolder("Assets/Animations", "Controllers");
        CreateFolder("Assets/Animations", "Clips");
        CreateFolder("Assets", "Art");
        CreateFolder("Assets/Art", "Characters");
        CreateFolder("Assets/Art", "Environment");

        // Move animation controllers
        Move("Assets/Scenes/ChatGPT Image Mar 17, 2026, 04_45_01 PM_0 1.controller", "Assets/Animations/Controllers/tree_v1_1.controller");
        Move("Assets/Scenes/ChatGPT Image Mar 17, 2026, 04_45_01 PM_0.controller",   "Assets/Animations/Controllers/tree_v1.controller");
        Move("Assets/Scenes/ChatGPT Image Mar 18, 2026, 11_44_19 AM_0.controller",   "Assets/Animations/Controllers/tree_v2.controller");
        Move("Assets/Scenes/ChatGPT Image Mar 18, 2026, 11_48_49 AM_0 1.controller", "Assets/Animations/Controllers/tree_v3_1.controller");
        Move("Assets/Scenes/ChatGPT Image Mar 18, 2026, 11_48_49 AM_0.controller",   "Assets/Animations/Controllers/tree_v3.controller");
        Move("Assets/Scenes/tree_AC.controller",                                      "Assets/Animations/Controllers/tree_AC.controller");
        Move("Assets/Scenes/trunk002/ChatGPT Image Mar 18, 2026, 01_20_16 PM_0 (1).controller", "Assets/Animations/Controllers/trunk_v1_1.controller");
        Move("Assets/Scenes/trunk002/ChatGPT Image Mar 18, 2026, 01_20_16 PM_0.controller",     "Assets/Animations/Controllers/trunk_v1.controller");

        // Move animation clips
        Move("Assets/Scenes/g_tree_anim2.anim",    "Assets/Animations/Clips/g_tree_anim2.anim");
        Move("Assets/Scenes/gree_tree_anim.anim",  "Assets/Animations/Clips/gree_tree_anim.anim");
        Move("Assets/Scenes/testyyy.anim",          "Assets/Animations/Clips/testyyy.anim");
        Move("Assets/Scenes/tree_grow_anim.anim",   "Assets/Animations/Clips/tree_grow_anim.anim");
        Move("Assets/Scenes/trunk001.anim",         "Assets/Animations/Clips/trunk001.anim");
        Move("Assets/Scenes/trunk88.anim",          "Assets/Animations/Clips/trunk88.anim");
        Move("Assets/Scenes/trunk002/New Animation.anim", "Assets/Animations/Clips/trunk002.anim");

        // Move environment art
        Move("Assets/Scenes/ChatGPT Image Mar 17, 2026, 04_20_06 PM.png", "Assets/Art/Environment/tree_sprite_v1.png");
        Move("Assets/Scenes/ChatGPT Image Mar 17, 2026, 04_45_01 PM.png", "Assets/Art/Environment/tree_sprite_v2.png");
        Move("Assets/Scenes/ChatGPT Image Mar 18, 2026, 11_44_19 AM.png", "Assets/Art/Environment/tree_sprite_v3.png");
        Move("Assets/Scenes/anim/ChatGPT Image Mar 18, 2026, 11_48_49 AM.png",   "Assets/Art/Environment/tree_sprite_v4.png");
        Move("Assets/Scenes/trunk002/ChatGPT Image Mar 18, 2026, 01_20_16 PM.png", "Assets/Art/Environment/trunk_sprite.png");

        // Move character art
        Move("Assets/Scenes/char1/ChatGPT Image Mar 18, 2026, 02_23_39 PM.png", "Assets/Art/Characters/char1_v1.png");
        Move("Assets/Scenes/char1/ChatGPT Image Mar 18, 2026, 03_43_05 PM.png", "Assets/Art/Characters/char1_v2.png");
        Move("Assets/Scenes/char1/ChatGPT Image Mar 18, 2026, 04_06_42 PM.png", "Assets/Art/Characters/char1_v3.png");
        Move("Assets/Scenes/char1/ChatGPT Image Mar 18, 2026, 08_32_48 PM.png", "Assets/Art/Characters/char1_v4.png");
        Move("Assets/char/ChatGPT Image Mar 19, 2026, 10_32_47 AM.png",         "Assets/Art/Characters/char2_v1.png");

        // Clean up empty folders
        AssetDatabase.DeleteAsset("Assets/Scenes/anim");
        AssetDatabase.DeleteAsset("Assets/Scenes/char1");
        AssetDatabase.DeleteAsset("Assets/Scenes/trunk002");
        AssetDatabase.DeleteAsset("Assets/char");

        AssetDatabase.Refresh();
        Debug.Log("Asset reorganization complete.");
    }

    static void CreateFolder(string parent, string name)
    {
        string path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder(parent, name);
    }

    static void Move(string from, string to)
    {
        if (AssetDatabase.LoadMainAssetAtPath(from) == null)
        {
            Debug.LogWarning($"Skipped (not found): {from}");
            return;
        }
        string error = AssetDatabase.MoveAsset(from, to);
        if (!string.IsNullOrEmpty(error))
            Debug.LogError($"Failed to move {from} -> {to}: {error}");
    }
}
