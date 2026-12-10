// (Play) #25/#26: plastic pieces bend and export. Temp/polybend.txt, one command (acts on the first copy of the newest POLY piece):
//   bend AT DEG [RADIUS]   a bend AT inches from the end (one undo step), toward its thin side
//   turn                   turns the bend line (before any bend)
//   info                   axis, bends, holes' places, the drawing child's mesh (faces only when bent)
//   undo / redo
//   export svg|dxf [mm]    the build's pieces to Temp/cut.svg|dxf (sheet files when several); prints the first file's start
var cmd = System.IO.File.ReadAllText("Temp/polybend.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
Protobot.Custom.CustomPartData newest = null;
foreach (var p in Protobot.Custom.CustomParts.OfKind("POLY")) if (newest == null || p.created > newest.created) newest = p;
GameObject part = null;
foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o != null && o.activeInHierarchy && o.GetComponent<Protobot.SavedObject>().id == newest.Id) { part = o; break; }
if (part == null) return "no copy of " + newest.Id;
var sb = new System.Text.StringBuilder();
if (cmd[0] == "bend") {
  var bend = new Protobot.Tools.PartBend.Bend { start = float.Parse(cmd[1], inv), angle = float.Parse(cmd[2], inv), toward = Protobot.Tools.PartBend.PlateToward(part), radius = cmd.Length > 3 ? float.Parse(cmd[3], inv) : 0.1f };
  Protobot.Tools.PartBend.Add(part, bend);
  sb.Append("bent; ");
}
if (cmd[0] == "turn") sb.Append("turned " + Protobot.Tools.PartBend.TurnBendLine(part) + "; ");
if (cmd[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); sb.Append("undo; "); }
if (cmd[0] == "redo") { Protobot.StateSystems.StateSystem.instance.Redo(); sb.Append("redo; "); }
if (cmd[0] == "export") {
  var layout = Protobot.Polycarb.SheetUsage.Plan();
  var fmt = cmd[1] == "dxf" ? Protobot.Polycarb.CutFiles.Format.Dxf : Protobot.Polycarb.CutFiles.Format.Svg;
  var files = Protobot.Polycarb.CutFiles.Write(layout, System.IO.Path.GetFullPath("Temp/cut." + cmd[1]), fmt, cmd.Length > 2);
  var sheets = Protobot.Polycarb.CutFiles.Sheets(Protobot.Polycarb.SheetUsage.Plan());
  sb.Append("files " + files.Count + ", pieces " + layout.pieces.Count + "; loops per sheet " + string.Join(",", sheets.ConvertAll(s => s.loops.Count + " (" + string.Join("/", s.loops.ConvertAll(l => l.Count)) + " pts)")) + "\n");
  foreach (var s in sheets) foreach (var l in s.loops) {
    var min = new Vector2(1e9f, 1e9f); var max = -min;
    foreach (var q in l) { min = Vector2.Min(min, q); max = Vector2.Max(max, q); }
    sb.Append("  loop " + (max - min).ToString("F3") + " at " + min.ToString("F3") + "\n");
  }
  sb.Append(System.IO.File.ReadAllText(files[0]).Substring(0, 400));
  return sb.ToString();
}
var bends = Protobot.Tools.PartBend.SavedBends(part);
var frame = Protobot.Tools.PartBend.Frame(part, Protobot.Tools.PartBend.Straight(part));
sb.Append("state '" + part.GetComponent<Protobot.SavedObject>().state + "' axis " + frame.axis + " length " + frame.length.ToString("F3") + " bends " + bends.Count + "\n");
sb.Append("mesh verts " + part.GetComponent<MeshFilter>().sharedMesh.vertexCount + " bounds " + part.GetComponent<MeshFilter>().sharedMesh.bounds.size.ToString("F3") + "\n");
foreach (var h in part.GetComponentsInChildren<Protobot.HoleCollider>(true)) sb.Append("  hole " + h.name + " local " + h.transform.localPosition.ToString("F3") + " fwd " + (h.transform.localRotation * Vector3.forward).ToString("F2") + "\n");
var d = part.transform.Find("Drawing");
if (d != null) {
  var m = d.GetComponent<MeshFilter>().sharedMesh;
  var block = new MaterialPropertyBlock(); d.GetComponent<MeshRenderer>().GetPropertyBlock(block);
  sb.Append("drawing mesh '" + m.name + "' tris " + m.triangles.Length / 3 + " of " + part.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3 + " filtered " + block.GetFloat("_Filtered"));
}
else sb.Append("no drawing");
return sb.ToString();
