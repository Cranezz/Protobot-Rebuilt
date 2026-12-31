// (Play, simulating, paused) records N physics steps itself (Temp/rec219.txt: N every): stages' heights and speeds, string slack/pull
var a = System.IO.File.ReadAllText("Temp/rec219.txt").Trim().Split(' '); int n = int.Parse(a[0]), every = int.Parse(a[1]);
var all = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(b => !b.isKinematic && b.mass >= 0.03f && Mathf.Abs(b.mass - 0.101f) > 0.001f).OrderByDescending(b => b.mass).ToList();
var fix = typeof(Protobot.Motion.Sandbox).GetMethod("FixedUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var inst = typeof(Protobot.Motion.Sandbox).GetField("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var was = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script; var sb = new System.Text.StringBuilder();
try { for (int i = 0; i < n; i++) { fix.Invoke(inst, null); Physics.Simulate(Time.fixedDeltaTime);
  if (i % every == 0) { sb.Append(i + ":"); foreach (var b in all.Skip(1)) sb.Append(" " + (b.worldCenterOfMass.y - all[0].worldCenterOfMass.y).ToString("F2") + "/" + b.linearVelocity.y.ToString("F0") + (b.angularVelocity.magnitude > 0.5f ? "w" + b.angularVelocity.magnitude.ToString("F0") : "")); foreach (var s in Protobot.Motion.Sandbox.Strings()) sb.Append(" s" + s.slack.ToString("F3") + "/" + s.tension.ToString("F0")); if (System.IO.File.Exists("Temp/rec219ropes.txt")) sb.Append(" | " + string.Join(" ", System.Text.RegularExpressions.Regex.Matches(Protobot.Motion.Sandbox.CascadeRopesText(), "length [0-9.]+ of [0-9.]+ pull [0-9.]+").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value.Replace("length ", "L").Replace(" of ", "/").Replace(" pull ", " P")))); sb.Append("\n"); } } }
finally { Physics.simulationMode = was; }
return "masses " + string.Join(" ", all.Select(b => b.mass.ToString("F3"))) + "\n" + sb;
