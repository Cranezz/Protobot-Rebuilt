var names = new[] { "Protobot/Finish", "Protobot/ThemeFx" };
var outp = new System.Text.StringBuilder();
foreach (var n in names) {
    var sh = UnityEngine.Shader.Find(n);
    if (sh == null) { outp.Append(n + ": not found\n"); continue; }
    var path = UnityEditor.AssetDatabase.GetAssetPath(sh);
    UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
    sh = UnityEngine.Shader.Find(n);
    var msgs = UnityEditor.ShaderUtil.GetShaderMessages(sh);
    outp.Append(n + ": error " + UnityEditor.ShaderUtil.ShaderHasError(sh) + ", messages " + msgs.Length + "\n");
    foreach (var m in msgs) outp.Append("  " + m.severity + " line " + m.line + ": " + m.message + "\n");
}
return outp.ToString();
