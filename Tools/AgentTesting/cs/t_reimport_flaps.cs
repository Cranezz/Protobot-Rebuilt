foreach (var f in new[] { "ZipTie.cs", "ZipTieTool.cs", "Chains.cs", "Sandbox.cs", "FlexGrip.cs" })
    UnityEditor.AssetDatabase.ImportAsset("Assets/ProtobotRebuilt/Scripts/Motion/" + f, UnityEditor.ImportAssetOptions.ForceUpdate);
UnityEditor.AssetDatabase.Refresh();
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "reimported";
