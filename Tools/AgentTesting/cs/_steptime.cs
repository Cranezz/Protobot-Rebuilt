// Play, a build loaded and settled: ms per physics step (Sandbox.StepOnce, paused) with the gear joints' bodies at
// 40/12 and 255/40 solver iterations; how many gear joints and bodies.
var t = typeof(Protobot.Motion.Sandbox); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var sb = new System.Text.StringBuilder();
var pp = System.IO.File.ReadAllText("Temp/geariter.txt").Trim().Split(' ');
foreach (var it in new[] { new[] { int.Parse(pp[0]), int.Parse(pp[1]) } }) {
  t.GetField("GearIterations", F).SetValue(null, it[0]); t.GetField("GearVelocityIterations", F).SetValue(null, it[1]);
  Protobot.Motion.Sandbox.Begin();
  var s = Protobot.Motion.Sandbox.Instance; s.SetPaused(true);
  for (var i = 0; i < 60; i++) s.StepOnce();
  var w = System.Diagnostics.Stopwatch.StartNew();
  for (var i = 0; i < 240; i++) s.StepOnce();
  w.Stop();
  var bodies = 0; foreach (var rb in UnityEngine.Object.FindObjectsByType<UnityEngine.Rigidbody>(UnityEngine.FindObjectsSortMode.None)) if (rb.gameObject.layer == 16) bodies++;
  var links = Protobot.Motion.Sandbox.GearLinksText().Split('|').Length;
  sb.AppendLine(it[0] + "/" + it[1] + ": " + (w.Elapsed.TotalMilliseconds / 240).ToString("F2") + " ms a step, bodies " + bodies + ", gear links " + (Protobot.Motion.Sandbox.GearLinksText() == "" ? 0 : links));
  s.SetPaused(false);
  Protobot.Motion.Sandbox.Stop();
}
return sb.ToString();
