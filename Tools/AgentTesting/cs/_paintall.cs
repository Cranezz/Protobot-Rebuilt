// (Play) #23: paint every metal part (or every part of a color) at once. Temp/paintall.txt: "metal HEX" / "undo" / "count".
var f = System.IO.File.ReadAllText("Temp/paintall.txt").Trim().Split(' ');
var parts = Protobot.PartsManager.FindLoadedObjects();
System.Func<int> Blue = () => { var n = 0; foreach (var p in parts) { var r = p.GetComponent<Renderer>(); if (r == null) continue; foreach (var m in r.sharedMaterials) if (m != null && Mathf.Abs(m.color.b - 0.749f) < 0.01f && m.color.r < 0.13f) { n++; break; } } return n; };
System.Func<int> Metal = () => { var n = 0; foreach (var p in parts) { var r = p.GetComponent<Renderer>(); if (r == null) continue; foreach (var m in r.sharedMaterials) if (m != null && m.HasProperty("_Metallic") && Mathf.Abs(m.GetFloat("_Metallic") - 0.754f) < 0.0005f) { n++; break; } } return n; };
if (f[0] == "metal") {
  Renderer pick = null;
  foreach (var p in parts) if (p.GetComponent<Protobot.SavedObject>().id.StartsWith("CCHL")) { pick = p.GetComponent<Renderer>(); break; }
  Color c; ColorUtility.TryParseHtmlString("#" + f[1], out c);
  var n = Protobot.Tools.PaintTool.PaintAlike(pick, 0, c);
  return "painted " + n + " of " + Metal() + " metal; now blue " + Blue() + " of " + parts.Count;
}
if (f[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); return "undone; blue " + Blue(); }
if (f[0] == "count") return "metal " + Metal() + " blue " + Blue() + " parts " + parts.Count;
return "?";
