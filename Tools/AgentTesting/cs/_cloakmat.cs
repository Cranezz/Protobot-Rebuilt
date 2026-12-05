// Makes Resources/Replays/Cloak.mat (the Protobot/Cloak shader) for private replays (Phase B).
var shader = UnityEngine.Shader.Find("Protobot/Cloak");
if (shader == null) return "no shader (not imported?)";
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/ProtobotRebuilt/Resources/Replays")) UnityEditor.AssetDatabase.CreateFolder("Assets/ProtobotRebuilt/Resources", "Replays");
var path = "Assets/ProtobotRebuilt/Resources/Replays/Cloak.mat";
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
if (mat == null) { mat = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(mat, path); }
else mat.shader = shader;
mat.SetFloat("_Bend", 0.04f); mat.SetFloat("_EdgeStrength", 0.7f);
UnityEditor.EditorUtility.SetDirty(mat);
UnityEditor.AssetDatabase.SaveAssets();
return "ok " + path + " supported " + shader.isSupported;
