// (Play, simulating, paused) Temp/rec219.txt N: runs N physics steps; the worst gap at any axle, the fastest part, the base's walk, each with its step
int n = int.Parse(System.IO.File.ReadAllText("Temp/rec219.txt").Trim().Split(' ')[0]);
var F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; var T = typeof(Protobot.Motion.Sandbox);
var fix = T.GetMethod("FixedUpdate", F); var inst = T.GetField("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var js = UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None).Where(j => j.connectedBody != null && j.angularXMotion == ConfigurableJointMotion.Free && j.xMotion == ConfigurableJointMotion.Locked && j.yMotion == ConfigurableJointMotion.Locked).ToList();
var all = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(b => !b.isKinematic).OrderByDescending(b => b.mass).ToList(); var jointed = new System.Collections.Generic.HashSet<Rigidbody>(); foreach (var j in UnityEngine.Object.FindObjectsByType<Joint>(FindObjectsSortMode.None)) { jointed.Add(j.GetComponent<Rigidbody>()); jointed.Add(j.connectedBody); }
var start = all[0].worldCenterOfMass; float gap = 0, fast = 0, jerk = 0; string gs = "", fs = "", js2 = ""; var last = all.ToDictionary(b => b, b => b.linearVelocity);
var was = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script;
try { for (int i = 0; i < n; i++) { fix.Invoke(inst, null); Physics.Simulate(Time.fixedDeltaTime);
  foreach (var j in js) { if (j == null) continue; var a = j.GetComponent<Rigidbody>(); var d = Vector3.Distance(a.transform.TransformPoint(j.anchor), j.connectedBody.transform.TransformPoint(j.connectedAnchor)); if (d > gap) { gap = d; gs = "m" + a.mass.ToString("F3") + " on m" + j.connectedBody.mass.ToString("F3") + " step " + i; } }
  foreach (var b in all) { if (b == null || !jointed.Contains(b)) continue; var v = b.linearVelocity; if (v.magnitude > fast) { fast = v.magnitude; fs = "m" + b.mass.ToString("F3") + " step " + i; } var dv = (v - last[b]).magnitude; if (dv > jerk && i > 0) { jerk = dv; js2 = "m" + b.mass.ToString("F3") + " step " + i; } last[b] = v; } } }
finally { Physics.simulationMode = was; }
return "gap " + gap.ToString("F3") + " (" + gs + ") fastest " + fast.ToString("F0") + " (" + fs + ") hardest knock " + jerk.ToString("F0") + " (" + js2 + ") base moved " + (all[0].worldCenterOfMass - start).ToString("F2");
