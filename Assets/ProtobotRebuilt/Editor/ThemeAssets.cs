using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// V2 (build 176, the theme template): the interface's font (Inter, OFL) and icons (Lucide, ISC).
// Tools > Protobot > Make Theme Fonts makes Inter's TMP font assets (dynamic, Roboto as a fallback for any letter
// Inter lacks) and puts them on the scene's V2 Interface. Icons in Resources/Icons import as sprites.
public class ThemeIconImport : AssetPostprocessor {
    private void OnPreprocessTexture() {
        if (!assetPath.Contains("/Resources/Icons/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Trilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}

public static class ThemeAssets {
    public const string Folder = "Assets/ProtobotRebuilt/Fonts/Inter/";
    private const string Roboto = "Assets/ProtobotRebuilt/Fonts/Roboto/";

    [MenuItem("Tools/Protobot/Make Theme Fonts")]
    public static void MakeFonts() {
        var regular = Make("Regular", "Roboto-Regular SDF");
        var medium = Make("Medium", "Roboto-Medium SDF");
        var semi = Make("SemiBold", "Roboto-Bold SDF");
        var bold = Make("Bold", "Roboto-Bold SDF");
        AssetDatabase.SaveAssets();
        AssignToScene(regular, medium, semi, bold);
        Debug.Log("[V2] Inter font assets made and set on the V2 Interface.");
    }

    public static TMP_FontAsset Load(string weight) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Folder + "Inter-" + weight + " SDF.asset");

    private static TMP_FontAsset Make(string weight, string fallback) {
        var path = Folder + "Inter-" + weight + " SDF.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (existing != null) return existing;
        var font = AssetDatabase.LoadAssetAtPath<Font>(Folder + "Inter-" + weight + ".ttf");
        var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        asset.name = "Inter-" + weight + " SDF";
        AssetDatabase.CreateAsset(asset, path);
        asset.atlasTexture.name = asset.name + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
        asset.material.name = asset.name + " Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        var back = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Roboto + fallback + ".asset");
        if (back != null) asset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { back };
        // Common characters drawn now so the first frames don't add them one by one.
        asset.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~°·×…‹›–—’“”½¼¾⅛");
        EditorUtility.SetDirty(asset);
        return asset;
    }

    public static void AssignToScene(TMP_FontAsset regular, TMP_FontAsset medium, TMP_FontAsset semi, TMP_FontAsset bold) {
        var scene = EditorSceneManager.GetActiveScene();
        var host = scene.GetRootGameObjects().Select(r => r.GetComponent<Protobot.Interface.Interface>()).FirstOrDefault(h => h != null);
        if (host == null) { Debug.LogWarning("[V2] No V2 Interface in the open scene."); return; }
        var so = new SerializedObject(host);
        so.FindProperty("regular").objectReferenceValue = regular;
        so.FindProperty("medium").objectReferenceValue = medium;
        so.FindProperty("semibold").objectReferenceValue = semi;
        so.FindProperty("bold").objectReferenceValue = bold;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
