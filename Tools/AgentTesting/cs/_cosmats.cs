// Makes Resources/Cosmetics/Neon.mat and Finish.mat (build 146: neon edges, plastic finishes and name plates), so their
// shaders ship in a player build.
var made = "";
foreach (var name in new[] { "Neon", "Finish" }) {
    var shader = UnityEngine.Shader.Find("Protobot/" + name);
    if (shader == null) return "no shader " + name + " (not imported?)";
    var path = "Assets/ProtobotRebuilt/Resources/Cosmetics/" + name + ".mat";
    var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (mat == null) { mat = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(mat, path); }
    else mat.shader = shader;
    made += name + " supported " + shader.isSupported + "; ";
}
UnityEditor.AssetDatabase.SaveAssets();
return made;
