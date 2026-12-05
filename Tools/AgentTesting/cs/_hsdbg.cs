var g = Protobot.Game.SkillsGame.Current;
var r = g.Rings[4];
var sb = new System.Text.StringBuilder();
foreach (var s in g.field.stakes) {
  var foot = g.field.ToWorld(s.position, s.bottom); var tip = g.field.ToWorld(s.position, s.top);
  var c = r.Center; var n = r.Axis; var best = 99f; var bestAlong = 99f;
  for (var i = 0; i <= 40; i++) { var p = UnityEngine.Vector3.Lerp(foot, tip, i / 40f); var d = p - c; var along = UnityEngine.Vector3.Dot(d, n); var rad = (d - along * n).magnitude; if (UnityEngine.Mathf.Abs(along) <= 1f && rad < best) { best = rad; bestAlong = along; } }
  sb.AppendLine(s.kind + " on " + Protobot.Game.HighStakesScoring.OnStake(r, foot, tip) + " best radial " + best.ToString("F2") + " foot " + foot.ToString("F1") + " tip " + tip.ToString("F1") + " c " + c.ToString("F1") + " n " + n.ToString("F2"));
}
return sb.ToString();
