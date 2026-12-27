// (Play) #50: mirrors t_platex's first plate over a wall beside it, and selects it for "export … sel".
var bf = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
GameObject p0 = null; foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.name == "PlateX1") p0 = p;
var had = new HashSet<GameObject>(Protobot.PartsManager.FindLoadedObjects());
Protobot.Tools.MirrorTool.Mirror(new List<GameObject> { p0 }, Vector3.right, Vector3.right * -3f, 0f);
var o = ""; GameObject made = null;
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && !had.Contains(p)) { made = p; o += p.name + " " + p.GetComponent<Protobot.SavedObject>().state + " at " + p.transform.position + " scale " + p.transform.localScale + "\n"; }
var T = typeof(Protobot.Builds.ModelExport); var F = System.Enum.Parse(T.GetNestedType("Format"), "Obj"); T.GetField("format", bf).SetValue(null, F);
foreach (var only in new[] { p0, made }) { if (only == null) continue; var s = T.GetMethod("Gather", bf).Invoke(null, new object[] { only });
  o += "sel shapes " + ((System.Collections.ICollection)s).Count + " triangles " + T.GetMethod("WriteObj", bf).Invoke(null, new object[] { System.IO.File.ReadAllText("Temp/platex.txt").Trim() + (only == p0 ? "a" : "b") + ".obj", s, 1f }) + "\n"; T.GetMethod("Free", bf).Invoke(null, new object[] { s }); }
return o;
