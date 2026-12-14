using UnityEditor;
using UnityEngine;
using Protobot.Game;

// V2: makes the game definitions (Resources/Games) the app loads its fields from. Run again after Import Field.
public static class GameDefinitionBuilder {
    private const string Folder = "Assets/ProtobotRebuilt/Resources/Games";

    [MenuItem("Tools/Protobot/Build Game Definitions")]
    public static void Build() {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/ProtobotRebuilt/Resources", "Games");
        Make("Override", "2026-27", "Override", 0);
        // V2 (build 188): RECF's Pinnacle, on Override's field models (GameField.Pinnacle lays them out its way)
        Make("Pinnacle", "2026-27", "Override", 1, "RECF", "Override");
        // V2 (build 141, issue #11): an earlier season, from VEX's official field CAD
        Make("High Stakes", "2024-25", "High Stakes", 2);
        AssetDatabase.SaveAssets();
    }

    private static void Make(string title, string season, string folder, int order, string program = "V5RC", string model = null) {
        var path = $"{Folder}/{title} {season}.asset";
        var definition = AssetDatabase.LoadAssetAtPath<GameDefinition>(path);
        if (definition == null) {
            definition = ScriptableObject.CreateInstance<GameDefinition>();
            AssetDatabase.CreateAsset(definition, path);
        }
        definition.title = title;
        definition.season = season;
        definition.program = program;
        definition.order = order;
        model ??= title;
        definition.field = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Protobot/Field/{folder}/{model} Field.prefab");
        definition.fieldLight = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Protobot/Field/{folder}/{model} Field (light).prefab");
        definition.skillsSeconds = 60f;
        EditorUtility.SetDirty(definition);
        Debug.Log($"[Game] {definition.Name}: field {(definition.field != null)}, light {(definition.fieldLight != null)} -> {path}");
    }
}
