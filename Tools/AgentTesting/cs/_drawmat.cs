// Makes Resources/Polycarbonate/Drawing.mat (the Protobot/Drawing shader) for drawings on plastic pieces (#24).
var shader = UnityEngine.Shader.Find("Protobot/Drawing");
if (shader == null) return "no shader (not imported?)";
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/ProtobotRebuilt/Resources/Polycarbonate")) UnityEditor.AssetDatabase.CreateFolder("Assets/ProtobotRebuilt/Resources", "Polycarbonate");
var path = "Assets/ProtobotRebuilt/Resources/Polycarbonate/Drawing.mat";
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
if (mat == null) { mat = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(mat, path); }
else mat.shader = shader;
UnityEditor.AssetDatabase.SaveAssets();
return "ok " + path + " supported " + shader.isSupported;
