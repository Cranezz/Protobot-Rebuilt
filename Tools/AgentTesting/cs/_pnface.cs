var g = Protobot.Game.SkillsGame.Current;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var t = typeof(Protobot.Game.SkillsGame);
g.SetTurn(45f);
var o = "after turn pose " + g.x.ToString("F2") + "," + g.y.ToString("F2") + " h " + g.heading + " fromwall " + g.FromWall.ToString("F2") + " front " + t.GetMethod("LoaderFront", flags).Invoke(g, null) + "\n";
foreach (var s in new[] { 0f, 2f, -2f, 4f, -4f }) {
  t.GetMethod("MoveAlong", flags).Invoke(g, new object[] { g.Slide + s });
  g.SetFromWall((float)t.GetMethod("LoaderFront", flags).Invoke(g, null) + 0.02f);
  o += "slide " + g.Slide.ToString("F2") + " pose " + g.x.ToString("F2") + "," + g.y.ToString("F2") + " fromwall " + g.FromWall.ToString("F2") + " :";
  foreach (var c in g.Checks()) if (!c.ok) o += " NO " + c.rule;
  o += "\n";
}
return o;
