foreach (var f in new[] { "CadImporter.cs", "Recognizer.cs", "PartSignatures.cs", "ShapeSignature.cs" })
    UnityEditor.AssetDatabase.ImportAsset("Assets/ProtobotRebuilt/Scripts/CAD Import/" + f, UnityEditor.ImportAssetOptions.ForceUpdate);
UnityEditor.AssetDatabase.ImportAsset("Assets/ProtobotRebuilt/Scripts/Custom Parts/ModelImport.cs", UnityEditor.ImportAssetOptions.ForceUpdate);
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "reimported";
