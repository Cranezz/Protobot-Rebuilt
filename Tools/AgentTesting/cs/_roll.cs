// Band roller tests (Temp/roll.txt): rig X Y Z APART TEETH [FAMILY] / make KIND EVERY TWIST / change KIND EVERY TWIST / info / undo / redo / clear
var cmd = System.IO.File.ReadAllText("Temp/roll.txt").Trim().Split(' ');
System.Func<int, float> F = i => float.Parse(cmd[i], System.Globalization.CultureInfo.InvariantCulture);
System.Func<System.Collections.Generic.List<UnityEngine.GameObject>> Rig = () => {
  var list = new System.Collections.Generic.List<UnityEngine.GameObject>();
  if (!System.IO.File.Exists("Temp/rollrig.txt")) return list;
  var c = System.IO.File.ReadAllText("Temp/rollrig.txt").Trim().Split(' ');
  for (int k = 0; k < 2; k++) {
    var at = new UnityEngine.Vector3(float.Parse(c[k*3]), float.Parse(c[k*3+1]), float.Parse(c[k*3+2]));
    UnityEngine.GameObject best = null; float bd = 0.2f;
    foreach (var e in Protobot.Motion.ChainLoop.AllSprockets()) { var d = (e.center - at).magnitude; if (d < bd) { bd = d; best = e.part; } }
    list.Add(best);
  }
  return list;
};
if (cmd[0] == "rig") {
  var c = new UnityEngine.Vector3(F(1), F(2), F(3)); float apart = F(4); var id = "SPKT-" + (cmd.Length > 6 ? cmd[6] : "Normal") + "-" + cmd[5] + "T";
  var axis = UnityEngine.Vector3.right;
  Protobot.EditorTools.MotionTestRig.Shaft(c, axis, (int)System.Math.Ceiling(apart + 2));
  var s = new System.Text.StringBuilder();
  foreach (var x in new[] { -apart / 2f, apart / 2f }) {
    var at = c + axis * x;
    var part = Protobot.EditorTools.MotionTestRig.Make(id, at, UnityEngine.Quaternion.LookRotation(axis));
    var f = Protobot.Motion.ChainLoop.SprocketFrame(part);
    part.transform.rotation = UnityEngine.Quaternion.FromToRotation(f.axis, axis) * part.transform.rotation;
    var f2 = Protobot.Motion.ChainLoop.SprocketFrame(part);
    part.transform.position += at - f2.center;
    s.Append(at.x + " " + at.y + " " + at.z + " ");
  }
  System.IO.File.WriteAllText("Temp/rollrig.txt", s.ToString().Trim());
  return "rig " + s;
}
if (cmd[0] == "make") {
  var r = Rig(); if (r.Count < 2 || r[0] == null || r[1] == null) return "no rig sprockets";
  var roller = Protobot.Motion.BandRollerTool.Make(r[0], r[1], Protobot.Motion.ElasticKind.Of(cmd[1]), int.Parse(cmd[2]), int.Parse(cmd[3]));
  return roller == null ? "refused" : "made: " + roller.Describe();
}
if (cmd[0] == "change") {
  var roller = Protobot.Motion.BandRoller.All[0];
  roller.Change(Protobot.Motion.ElasticKind.Of(cmd[1]), int.Parse(cmd[2]), int.Parse(cmd[3]));
  return roller.Describe();
}
var path = System.IO.Path.GetFullPath("Temp/roll_roundtrip.pbb");
if (cmd[0] == "save") { Protobot.Builds.BuildFile.Write(path, Protobot.Builds.SceneBuild.ToBuildData()); return "saved"; }
if (cmd[0] == "load") { Protobot.PartsManager.DestroyLoadedObjects(); Protobot.Builds.SceneBuild.GenerateBuild(Protobot.Builds.BuildFile.Read(path)); return "loaded"; }
if (cmd[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); return "undo, rollers " + Protobot.Motion.BandRoller.All.Count; }
if (cmd[0] == "redo") { Protobot.StateSystems.StateSystem.instance.Redo(); return "redo, rollers " + Protobot.Motion.BandRoller.All.Count; }
var sb = new System.Text.StringBuilder("rollers " + Protobot.Motion.BandRoller.All.Count + "\n");
foreach (var r in Protobot.Motion.BandRoller.All) {
  var so = r.GetComponent<Protobot.SavedObject>();
  var mf = r.GetComponent<UnityEngine.MeshFilter>();
  if (r.gameObject.layer == 12) { sb.AppendLine("(deleted layer) " + so.id); continue; }
  sb.AppendLine(so.id + " deleted " + Protobot.Extensions.IsDeleted(r.gameObject) + " state " + so.state + " a " + (r.a ? r.a.name : "-") + " b " + (r.b ? r.b.name : "-") + " verts " + mf.sharedMesh.vertexCount + " pos " + r.transform.position.ToString("F2"));
  sb.AppendLine("  " + r.Describe().Replace("\n", " | "));
  var pn = r.GetComponent<Parts_List.PartName>(); sb.AppendLine("  name " + pn.name + " g " + pn.weightInGrams + " price " + Protobot.Builds.PartPrices.VexEach(r.gameObject));
}
return sb.ToString();
