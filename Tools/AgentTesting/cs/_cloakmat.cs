// Makes Resources/Replays/Cloak.mat (the Protobot/Cloak shader) for private replays (Phase B).
var shader = UnityEngine.Shader.Find("Protobot/Cloak");
if (shader == null) return "no shader (not imported?)";
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/ProtobotRebuilt/Resources/Replays")) UnityEditor.AssetDatabase.CreateFolder("Assets/ProtobotRebuilt/Resources", "Replays");
var path = "Assets/ProtobotRebuilt/Resources/Replays/Cloak.mat";
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
if (mat == null) { mat = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(mat, path); }
else mat.shader = shader;
mat.SetColor("_Tint", new UnityEngine.Color(0.97f, 0.99f, 1f, 1f)); mat.SetFloat("_Bend", 0.01f); mat.SetFloat("_EdgePower", 5f); mat.SetFloat("_EdgeStrength", 0.3f); mat.SetFloat("_Ripple", 0.12f);
UnityEditor.EditorUtility.SetDirty(mat);
UnityEditor.AssetDatabase.SaveAssets();
return "ok " + path + " supported " + shader.isSupported;
