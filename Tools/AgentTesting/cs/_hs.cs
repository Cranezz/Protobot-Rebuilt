// Play: High Stakes tests. Temp/hs.txt: "open skills|match|prog [red|blue]" / "state" / "run" / "read" /
// "ringon RING GOAL" (a Ring dropped over a Mobile Goal's stake) / "ringwall RING red|blue|near|far|high" / "goalcorner GOAL SX SY" /
// "end" / "setup" / "exit" / "pose X Y H"
var cmd = System.IO.File.ReadAllText("Temp/hs.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
var game = Protobot.Game.SkillsGame.Current;
System.Func<string> State = () => {
  var g = Protobot.Game.SkillsGame.Current;
  if (g == null) return "no game";
  var s = new System.Text.StringBuilder();
  s.AppendLine(g.definition.Name + " " + g.mode + " state " + g.state + " red " + g.Red + " pose " + g.x.ToString("F2") + "," + g.y.ToString("F2") + " h " + g.heading.ToString("F1") + " size " + g.depth.ToString("F1") + "x" + g.width.ToString("F1") + "x" + g.height.ToString("F1") + " fromWall " + g.FromWall.ToString("F2"));
  foreach (var c in g.Checks()) s.AppendLine((c.ok ? "  OK  " : "  NO  ") + c.rule);
  s.AppendLine("stakes " + g.field.stakes.Count + " ladder " + g.field.Ladder.Count + " spots " + g.field.PieceSpots().Count);
  foreach (var st in g.field.stakes) s.AppendLine("  " + st.kind + " " + st.alliance + " at " + st.position.ToString("F1") + " " + st.bottom.ToString("F1") + "-" + st.top.ToString("F1"));
  s.AppendLine("rings " + g.Rings.Count + " goals " + g.MobileGoals.Count + " score " + g.score.total + " red " + g.score.red + " blue " + g.score.blue + " match " + g.score.match);
  foreach (var d in g.score.details) s.AppendLine("  " + d);
  foreach (var i in g.score.items) s.AppendLine("  item " + i.kind + " " + i.points + " @ " + i.where);
  return s.ToString();
};
switch (cmd[0]) {
  case "open": {
    var def = System.Linq.Enumerable.First(Protobot.Game.GameDefinition.All(), d => d.HighStakes);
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
  case "rings": {
    var o = new System.Text.StringBuilder();
    for (var i = 0; i < game.Rings.Count; i++) { var r = game.Rings[i]; if (r == null) continue; var c = r.Center; o.AppendLine(i + " " + r.color + " " + game.field.ToField(c).ToString("F1") + " h " + game.field.HeightOf(c).ToString("F1") + " axis.y " + r.Axis.y.ToString("F2")); }
    return o.ToString();
  }
  case "read": game.score = game.Evaluate(); return State();
  case "ringon": case "ringwall": {
    var ring = game.Rings[int.Parse(cmd[1])];
    UnityEngine.Vector3 tip;
    if (cmd[0] == "ringon") tip = game.MobileGoals[int.Parse(cmd[2])].Top;
    else {
      var w = cmd[2];
      var st = System.Linq.Enumerable.First(game.field.stakes, s => w == "high" ? s.kind == Protobot.Game.GameField.StakeKind.High
        : w == "red" ? s.alliance == Protobot.Game.PieceColor.Red : w == "blue" ? s.alliance == Protobot.Game.PieceColor.Blue
        : s.kind == Protobot.Game.GameField.StakeKind.Neutral && (w == "near" ? s.position.y < 0 : s.position.y > 0));
      tip = game.field.ToWorld(st.position, st.top);
    }
    // the ring's middle 2" above the tip, its hole's axis up
    var rot = UnityEngine.Quaternion.FromToRotation(ring.transform.TransformDirection(ring.axisLocal), UnityEngine.Vector3.up) * ring.transform.rotation;
    var pos = tip + UnityEngine.Vector3.up * 2f - rot * ring.centerLocal;
    ring.body.position = pos; ring.body.rotation = rot; ring.transform.SetPositionAndRotation(pos, rot);
    ring.body.linearVelocity = UnityEngine.Vector3.zero; ring.body.angularVelocity = UnityEngine.Vector3.zero; ring.body.WakeUp();
    return "ring " + cmd[1] + " " + ring.color + " dropped at " + pos.ToString("F1");
  }
  case "goalcorner": {
    var goal = game.MobileGoals[int.Parse(cmd[1])];
    var to = game.field.ToWorld(new UnityEngine.Vector2(float.Parse(cmd[2]), float.Parse(cmd[3])), 0f);
    var d = to - goal.Base; d.y = 0f;
    goal.body.position += d; goal.transform.position += d; goal.body.WakeUp();
    return "goal moved " + d.ToString("F1");
  }
}
return "?";
