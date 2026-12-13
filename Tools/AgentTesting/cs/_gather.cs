var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Protobot.Editor.BuildNumberStep") ?? a.GetTypes().FirstOrDefault(x => x.Name == "BuildNumberStep")).FirstOrDefault(x => x != null);
if (t == null) return "no BuildNumberStep";
t.GetMethod("PatchNotes").Invoke(null, null);
UnityEditor.AssetDatabase.Refresh();
return "gathered " + System.IO.File.ReadAllText("Assets/ProtobotRebuilt/Resources/Version/PatchNotes.txt").Substring(0, 80);
