// Makes Resources/Cosmetics/Glow.mat (the Protobot/Glow shader) for cosmetics (Phase C).
var shader = UnityEngine.Shader.Find("Protobot/Glow");
if (shader == null) return "no shader (not imported?)";
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/ProtobotRebuilt/Resources/Cosmetics")) UnityEditor.AssetDatabase.CreateFolder("Assets/ProtobotRebuilt/Resources", "Cosmetics");
var path = "Assets/ProtobotRebuilt/Resources/Cosmetics/Glow.mat";
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
if (mat == null) { mat = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(mat, path); }
else mat.shader = shader;
UnityEditor.AssetDatabase.SaveAssets();
return "ok " + path + " supported " + shader.isSupported;
