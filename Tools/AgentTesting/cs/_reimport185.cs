// Forces Unity to import build 185's edits (a refresh sometimes misses them) and recompile.
foreach (var p in new[] { "Assets/ProtobotRebuilt/Scripts/Tools/BendTool.cs", "Assets/ProtobotRebuilt/Scripts/Polycarbonate/SheetEditor.Typed.cs",
    "Assets/ProtobotRebuilt/Scripts/Polycarbonate/SheetEditor.cs", "Assets/ProtobotRebuilt/Scripts/Builds/DemoPlayer.cs" })
    UnityEditor.AssetDatabase.ImportAsset(p, UnityEditor.ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "reimported";
