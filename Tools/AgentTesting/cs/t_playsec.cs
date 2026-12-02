// (Play) opens the Play page on section N (Temp/playsec.txt)
var t = typeof(Protobot.Game.PlayPage);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
Protobot.Interface.Workspace.Switch(Protobot.Interface.Workspace.Kind.Play);
var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Game.PlayPage>();
if (page == null) return "no page";
var st = t.GetNestedType("Section", bf);
try { t.GetMethod("Show", bf, null, new[] { st }, null).Invoke(page, new object[] { System.Enum.ToObject(st, int.Parse(System.IO.File.ReadAllText("Temp/playsec.txt").Trim())) }); } catch (System.Exception e) { return e.InnerException?.ToString(); }
return "shown";
