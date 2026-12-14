// Play: Pinnacle tests. Temp/pn.txt: "open skills|match|prog [red|blue]" / "state" / "run" / "end" / "setup" / "exit" /
// "pose X Y H" / "pieces" (every pin/cup: kind, field x,y, height) / "read" / "stack GOAL KIND..." (drops pieces onto a goal:
// KIND = cup|Red-Neutral|Blue-Neutral|Neutral-Neutral|Red-Blue, each with its listed half up; e.g. "stack 0 cup Red-Neutral:Red")
var cmd = System.IO.File.ReadAllText("Temp/pn.txt").Trim().Split(' ');
var game = Protobot.Game.SkillsGame.Current;
System.Func<string> State = () => {
  var g = Protobot.Game.SkillsGame.Current;
  if (g == null) return "no game";
  var s = new System.Text.StringBuilder();
  s.AppendLine(g.definition.Name + " " + g.mode + " state " + g.state + " red " + g.Red + " pose " + g.x.ToString("F2") + "," + g.y.ToString("F2") + " h " + g.heading.ToString("F1") + " size " + g.depth.ToString("F1") + "x" + g.width.ToString("F1") + "x" + g.height.ToString("F1") + " legal " + g.Legal);
  foreach (var c in g.Checks()) s.AppendLine((c.ok ? "  OK  " : "  NO  ") + c.rule);
  s.AppendLine("goals " + g.field.goals.Count + " loaders " + g.field.loaderBoxes.Count + " spots " + g.field.PieceSpots().Count);
  foreach (var go in g.field.goals) s.AppendLine("  goal " + go.position.ToString("F1") + " alliance " + go.alliance + " mid " + go.Midfield + " q " + go.quadrant);
  foreach (var lb in g.field.loaderBoxes) s.AppendLine("  loader " + lb.box + " red " + lb.red);
  s.AppendLine("score " + g.score.total + " red " + g.score.red + " blue " + g.score.blue + " match " + g.score.match);
  foreach (var d in g.score.details) s.AppendLine("  " + d);
  foreach (var i in g.score.items) s.AppendLine("  item " + i.kind + " " + i.points + " @ " + i.where);
  return s.ToString();
};
switch (cmd[0]) {
  case "open": {
    var def = System.Linq.Enumerable.First(Protobot.Game.GameDefinition.All(), d => d.Pinnacle);
    var mode = cmd[1] == "match" ? Protobot.Game.SkillsGame.Mode.Match : cmd[1] == "prog" ? Protobot.Game.SkillsGame.Mode.Programming : Protobot.Game.SkillsGame.Mode.Skills;
    Protobot.Game.SkillsGame.Open(def, true, mode);
    if (cmd.Length > 2 && Protobot.Game.SkillsGame.Current != null) Protobot.Game.SkillsGame.Current.SetAlliance(cmd[2] == "red");
    return State();
  }
  case "state": return State();
  case "run": game.StartRun(); return State();
  case "end": game.EndRun(); return State();
  case "setup": game.BackToSetup(); return State();
  case "exit": game.Exit(); return "exited";
  case "pose": game.SetPose(float.Parse(cmd[1]), float.Parse(cmd[2]), float.Parse(cmd[3])); return State();
  case "other": game.OtherLoader(); return State();
  case "face": game.Face(float.Parse(cmd[1])); return State();
  case "slide": game.SetSlide(float.Parse(cmd[1])); game.KeepLegal(); return State();
  case "read": game.score = game.Evaluate(); return State();
  case "sim": {
    var o = new System.Text.StringBuilder();
    var f = game.field;
    for (var i = 0; i < game.Pins.Count; i++) { var p = game.Pins[i]; if (p == null) continue; o.AppendLine("pin " + i + " " + p.ColorOf(0) + "/" + p.ColorOf(1) + " at " + f.ToField(p.transform.position).ToString("F1") + " h " + f.HeightOf(p.transform.position).ToString("F2") + " axis.y " + p.Axis.y.ToString("F2")); }
    for (var i = 0; i < game.Cups.Count; i++) { var c = game.Cups[i]; if (c == null) continue; o.AppendLine("cup " + i + " at " + f.ToField(c.transform.position).ToString("F1") + " h " + f.HeightOf(c.transform.position).ToString("F2")); }
    return o.ToString();
  }
  case "putpin": case "putcup": {
    // putpin I GX GY H UPCOLOR / putcup I GX GY H [opaqueup]
    var f = game.field;
    var at = f.ToWorld(new UnityEngine.Vector2(float.Parse(cmd[2]), float.Parse(cmd[3])), float.Parse(cmd[4]));
    UnityEngine.Rigidbody rb; UnityEngine.Quaternion rot;
    if (cmd[0] == "putpin") {
      var p = game.Pins[int.Parse(cmd[1])]; rb = p.GetComponent<UnityEngine.Rigidbody>();
      var half = p.ColorOf(0).ToString() == cmd[5] ? 0 : 1;
      var dir = p.End(half) - p.transform.position;
      rot = UnityEngine.Quaternion.FromToRotation(dir, f.transform.up) * p.transform.rotation;
    } else {
      var c = game.Cups[int.Parse(cmd[1])]; rb = c.GetComponent<UnityEngine.Rigidbody>();
      rot = c.transform.rotation;
      if (cmd.Length > 5) rot = UnityEngine.Quaternion.AngleAxis(180f, f.transform.right) * rot;
    }
    rb.position = at; rb.rotation = rot; rb.transform.SetPositionAndRotation(at, rot); rb.linearVelocity = UnityEngine.Vector3.zero; rb.angularVelocity = UnityEngine.Vector3.zero; rb.WakeUp();
    return "put";
  }
  case "left": typeof(Protobot.Game.SkillsGame).GetField("pinnacleLeftLoader", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(game, true); return "left";
  case "touch": {
    var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    var t = typeof(Protobot.Game.SkillsGame).GetMethod("RobotTouchesLoader", flags).Invoke(game, new object[] { true });
    var rc = (System.Collections.Generic.List<Collider>)typeof(Protobot.Game.SkillsGame).GetMethod("RobotColliders", flags).Invoke(game, null);
    var lr = game.field.LoaderZones(true); var lb = game.field.LoaderZones(false);
    var o = "touch red " + t + " robot colliders " + rc.Count + " loader colliders red " + lr.Count + " blue " + lb.Count;
    foreach (var c in lr) o += "\n  " + c.name + " " + game.field.ToField(c.bounds.center).ToString("F1") + " size " + c.bounds.size.ToString("F1");
    float minX = 999; foreach (var c in rc) minX = System.Math.Min(minX, game.field.ToField(c.bounds.min).x < game.field.ToField(c.bounds.max).x ? game.field.ToField(c.bounds.min).x : game.field.ToField(c.bounds.max).x);
    return o + "\nrobot min field x " + minX + " left " + typeof(Protobot.Game.SkillsGame).GetField("pinnacleLeftLoader", flags).GetValue(game);
  }
  case "pieces": {
    var o = new System.Text.StringBuilder();
    var f = game.field;
    var list = new System.Collections.Generic.List<Transform>();
    foreach (var t in f.GetComponentsInChildren<Transform>(true)) if ((t.name.StartsWith("276-9250-80x") || t.name.StartsWith("276-9250-81x")) && t.gameObject.activeInHierarchy && (t.parent == null || !t.parent.name.StartsWith("276-9250-8"))) list.Add(t);
    o.AppendLine("model pieces " + list.Count);
    foreach (var t in list) {
      var b = Protobot.Game.GameField.MeshBounds(t); var p = f.ToField(b.center);
      var halves = "";
      foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) { var d = t.TransformDirection(t.InverseTransformDirection(r.transform.forward)); halves += " " + Protobot.Game.ElementShapes.ColorOf(r) + (f.transform.InverseTransformDirection(r.transform.forward).y > 0.5f ? "^" : f.transform.InverseTransformDirection(r.transform.forward).y < -0.5f ? "v" : "~" + f.ToField(f.transform.position + r.transform.forward).ToString("F1")); }
      if (System.Math.Abs(p.x) < 80 && System.Math.Abs(p.y) < 80) o.AppendLine("  " + t.name.Substring(0, System.Math.Min(30, t.name.Length)) + " at " + p.ToString("F1") + " h " + b.center.y.ToString("F2") + " top " + b.max.y.ToString("F2") + halves);
    }
    var pins = game.Pins; var cups = game.Cups;
    o.AppendLine("sim pins " + (pins == null ? -1 : pins.Count) + " cups " + (cups == null ? -1 : cups.Count));
    return o.ToString();
  }
}
return "?";
