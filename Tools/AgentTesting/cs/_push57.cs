// (Play, Simulate running; pushes and records heights in one call) Temp/push57.txt = upward speed (in/s) given to the outer stages (x -3.3) and stage 2 (x -2.3)
var v = float.Parse(System.IO.File.ReadAllText("Temp/push57.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture); var n = 0;
var f = typeof(Protobot.Motion.Sandbox).GetField("bodyOf", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var sb = UnityEngine.Object.FindObjectsByType<Protobot.Motion.Sandbox>(FindObjectsSortMode.None).First(x => ((System.Collections.IDictionary)f.GetValue(x)).Count > 0);
var map = (System.Collections.IDictionary)f.GetValue(sb); var seen = new HashSet<Rigidbody>();
foreach (System.Collections.DictionaryEntry e in map) { var g = (GameObject)e.Key; if (g == null || !g.name.Contains("25)") || g.transform.position.x > -2f) continue;
  var rb = (Rigidbody)e.Value.GetType().GetField("rb").GetValue(e.Value); if (seen.Add(rb)) { var s = g.transform.position.x < -3f ? 2f : 1f; rb.linearVelocity = Vector3.up * v * s; n++; } }
var frames = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor").GetMethod("Frames"); var outp = n + " bodies\n";
var chs = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id == "CCHL-1x2-25" && o.transform.position.z < -7f).OrderByDescending(o => o.transform.position.x).ToList();
var most = new float[3]; var least = new float[3]; var side = 0f;
for (var i = 0; i < 24; i++) { var g0 = Time.time; frames.Invoke(null, new object[] { 2 });
  for (var k = 0; k < 3; k++) { var d = Protobot.Motion.Sandbox.SimPoint(chs[k].gameObject, chs[k].transform.position) - chs[k].transform.position; var d0 = Protobot.Motion.Sandbox.SimPoint(chs[0].gameObject, chs[0].transform.position) - chs[0].transform.position; most[k] = Mathf.Max(most[k], d.y - d0.y); least[k] = Mathf.Min(least[k], d.y - d0.y); d -= d0; d.y = 0; side = Mathf.Max(side, d.magnitude); }
  if (i % 3 == 0) outp += (Time.time - g0).ToString("F3") + " s: " + string.Join(" ", chs.Select(c => (Protobot.Motion.Sandbox.SimPoint(c.gameObject, c.transform.position).y - c.transform.position.y).ToString("F2"))) + "\n"; }
UnityEditor.EditorApplication.isPaused = false;
return outp + "highest " + string.Join(" ", most.Select(x => x.ToString("F2"))) + " lowest " + string.Join(" ", least.Select(x => x.ToString("F2"))) + " sideways " + side.ToString("F2");
