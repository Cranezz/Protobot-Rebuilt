// (Edit mode) makes Resources/Games/Pinnacle 2026-27.asset: RECF's game on Override's field models
var ov = Resources.LoadAll<Protobot.Game.GameDefinition>("Games").First(g => g.title == "Override");
var path = "Assets/ProtobotRebuilt/Resources/Games/Pinnacle 2026-27.asset";
var def = UnityEditor.AssetDatabase.LoadAssetAtPath<Protobot.Game.GameDefinition>(path);
var made = def == null;
if (made) def = ScriptableObject.CreateInstance<Protobot.Game.GameDefinition>();
def.title = "Pinnacle"; def.season = "2026-27"; def.program = "RECF"; def.field = ov.field; def.fieldLight = ov.fieldLight; def.skillsSeconds = 60f; def.order = 1;
if (made) UnityEditor.AssetDatabase.CreateAsset(def, path); else UnityEditor.EditorUtility.SetDirty(def);
// High Stakes after it
var hs = Resources.LoadAll<Protobot.Game.GameDefinition>("Games").FirstOrDefault(g => g.title == "High Stakes");
if (hs != null && hs.order <= 1) { hs.order = 2; UnityEditor.EditorUtility.SetDirty(hs); }
UnityEditor.AssetDatabase.SaveAssets();
return (made ? "made " : "updated ") + path + "; games: " + string.Join(", ", Protobot.Game.GameDefinition.All().Select(g => g.Name + " #" + g.order));
