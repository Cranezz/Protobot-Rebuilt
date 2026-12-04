// Force-imports every script under Assets/ProtobotRebuilt/Scripts changed in the last 30 minutes (Unity in the
// background sometimes misses edits), then asks for a compile.
var n = 0;
var since = System.DateTime.Now.AddMinutes(-30);
foreach (var f in System.IO.Directory.GetFiles("Assets/ProtobotRebuilt/Scripts", "*.cs", System.IO.SearchOption.AllDirectories)) {
    if (System.IO.File.GetLastWriteTime(f) < since) continue;
    UnityEditor.AssetDatabase.ImportAsset(f.Replace(System.IO.Path.DirectorySeparatorChar, '/'), UnityEditor.ImportAssetOptions.ForceUpdate);
    n++;
}
UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
return "reimported " + n;
