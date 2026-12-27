// (Play, Simulate just started by _simon.cs) drives the lift as _flywho.cs; on a bad run (a body past 60 in/s) prints, for the 14 frames before it: the main body's
// turn rate, the stages' speeds and the 4 strongest joints (lbf). Temp/flyset.txt: "Field=value" lines set on Sandbox's static switches first.
var S = typeof(Protobot.Motion.Sandbox); var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
var frames = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor").GetMethod("Frames");
var fi = S.GetField("bodyOf", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var sb = UnityEngine.Object.FindObjectsByType<Protobot.Motion.Sandbox>(FindObjectsSortMode.None).First(x => ((System.Collections.IDictionary)fi.GetValue(x)).Count > 0);
var lifts = Protobot.Motion.MotorDrive.All.Where(m => m != null && Protobot.Motion.Controls.Side(m.gameObject) == "").ToList();
System.Func<Protobot.Motion.MotorDrive, float> W = m => Protobot.Motion.Controls.ForwardKey(m.gameObject) == UnityEngine.InputSystem.Key.J ? -1f : 1f;
var cnt = new Dictionary<Rigidbody, int>(); var nm = new Dictionary<Rigidbody, string>();
foreach (System.Collections.DictionaryEntry e in (System.Collections.IDictionary)fi.GetValue(sb)) { var rb = (Rigidbody)e.Value.GetType().GetField("rb").GetValue(e.Value); if (rb == null) continue; cnt[rb] = cnt.TryGetValue(rb, out var c) ? c + 1 : 1; nm[rb] = "m" + rb.mass.ToString("F2") + (rb.worldCenterOfMass.x < -2 ? "L" : rb.worldCenterOfMass.x > 2 ? "R" : "") + (rb.worldCenterOfMass.y > 10 ? "top" : ""); }
var main = cnt.Keys.OrderByDescending(b => b.mass).First(); var stages = cnt.Keys.Where(b => b.mass > 0.05f && b != main).OrderByDescending(b => b.mass).ToList();
var joints = cnt.Keys.SelectMany(b => b.GetComponents<Joint>()).ToList(); var lb = 4.448f * (float)S.GetField("Newton", bf).GetRawConstantValue();
System.Func<Joint, string> J = j => { var c = j as ConfigurableJoint; var k = c == null ? "band" : c.linearLimit.limit > 20 ? "chain" : c.xMotion == ConfigurableJointMotion.Limited ? "slide" : "hinge"; return k + " " + nm[j.GetComponent<Rigidbody>()] + ">" + (j.connectedBody ? nm[j.connectedBody] : "world") + " " + (j.currentForce / lb).ToString("F0"); };
S.GetField("DebugStrings", bf).SetValue(null, true); var dbg = new List<string>();
var lines = new List<string>(); var peak = 0f; var bad = -1; var t0 = Time.time;
for (var i = 0; i < 135 && (bad < 0 || i < bad + 2); i++) {
  if (i == 15) foreach (var m in lifts) m.Manual = W(m); if (i == 75) foreach (var m in lifts) m.Manual = -W(m);
  frames.Invoke(null, new object[] { 2 });
  var v = cnt.Keys.Max(b => b.linearVelocity.magnitude); peak = Mathf.Max(peak, v); if (v > 60f && bad < 0) bad = i;
  dbg.Add(i + " " + ((string)S.GetMethod("StringDebug", bf).Invoke(null, null)).Trim());
  lines.Add(i + " " + (Time.time - t0).ToString("F3") + " v" + v.ToString("F0") + " main w" + main.angularVelocity.ToString("F2") + " v" + main.linearVelocity.ToString("F1") + " | " + string.Join(" ", stages.Select(s => nm[s] + " y" + s.worldCenterOfMass.y.ToString("F2") + " v" + s.linearVelocity.ToString("F1") + " w" + s.angularVelocity.ToString("F1"))) + " | " + string.Join("; ", joints.Where(j => j != null).OrderByDescending(j => j.currentForce.magnitude).Take(4).Select(J)));
}
foreach (var m in lifts) m.Manual = 0f; Protobot.Motion.Sandbox.Toggle(); UnityEditor.EditorApplication.isPaused = false;
S.GetField("DebugStrings", bf).SetValue(null, false); System.IO.File.WriteAllText("Temp/flytrace.txt", string.Join("\n\n", dbg));
return "peak " + peak.ToString("F0") + (bad >= 0 ? " BAD at " + bad + "\n" + string.Join("\n", lines.Skip(Mathf.Max(0, bad - 14))) : "") + "\nfixed " + Time.fixedDeltaTime + " every 20: " + string.Join("\n", lines.Where((l, i) => i % 25 == 10).Select(l => l.Substring(0, Mathf.Min(330, l.Length))));
