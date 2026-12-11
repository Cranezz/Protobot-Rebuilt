// Makes Resources/Themes/ThemeFx.mat (the Protobot/ThemeFx UI shader: case themes' animated backgrounds).
var shader = UnityEngine.Shader.Find("Protobot/ThemeFx");
if (shader == null) return "no shader (not imported?)";
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/ProtobotRebuilt/Resources/Themes")) UnityEditor.AssetDatabase.CreateFolder("Assets/ProtobotRebuilt/Resources", "Themes");
var path = "Assets/ProtobotRebuilt/Resources/Themes/ThemeFx.mat";
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
if (mat == null) { mat = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(mat, path); }
else mat.shader = shader;
UnityEditor.AssetDatabase.SaveAssets();
return "ok " + path + " supported " + shader.isSupported;
