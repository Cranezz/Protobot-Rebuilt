foreach (var p in new[] { "Assets/ProtobotRebuilt/Scripts/Tools/TransformToolOptions.cs", "Assets/ProtobotRebuilt/Scripts/Tools/ArrowNudge.cs", "Assets/ProtobotRebuilt/Scripts/Tools/FlushTool.cs",
    "Assets/ProtobotRebuilt/Scripts/V2 Interface/PartMenu.cs", "Assets/ProtobotRebuilt/Scripts/Polycarbonate/SheetEditor.Tools.cs", "Assets/ProtobotRebuilt/Scripts/Polycarbonate/SheetEditor.Side.cs",
    "Assets/ProtobotRebuilt/Scripts/Polycarbonate/SheetEditor.Draw.cs" })
    UnityEditor.AssetDatabase.ImportAsset(p, UnityEditor.ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "reimported";
