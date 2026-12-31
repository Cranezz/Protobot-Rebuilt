// (Play, simulating) Temp/sync219.txt "N fresh": N physics steps with the motors as they are (set by _gamblift.cs; 1 = forget the turns so far); per train: its shafts, and the worst difference between its shafts' turns over their ratios (degrees)
var a0 = System.IO.File.ReadAllText("Temp/sync219.txt").Trim().Split(' '); int n = int.Parse(a0[0]), fresh = int.Parse(a0[1]);
var F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var T = typeof(Protobot.Motion.Sandbox);
var fix = T.GetMethod("FixedUpdate", F); var inst = T.GetField("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var trains = ((System.Collections.IEnumerable)T.GetField("trains", F).GetValue(inst)).Cast<object>().ToList();
var lifts = Protobot.Motion.MotorDrive.All.Where(m => m != null && Protobot.Motion.Controls.Side(m.gameObject) == "").ToList();
var rot = new System.Collections.Generic.List<(int t, Rigidbody rb, Rigidbody fr, Vector3 ax, float k)>(); int ti = 0;
foreach (var t in trains) { foreach (var r in (System.Collections.IEnumerable)t.GetType().GetField("rotors", F).GetValue(t)) { var v = (System.ValueTuple<Rigidbody, Rigidbody, Vector3, Vector3, float>)r; rot.Add((ti, v.Item1, v.Item2, v.Item3, v.Item5)); } ti++; }
System.Func<int, Quaternion> rel = i => (rot[i].fr != null ? Quaternion.Inverse(rot[i].fr.rotation) : Quaternion.identity) * rot[i].rb.rotation;
var last = new Quaternion[rot.Count]; var kept = System.AppDomain.CurrentDomain.GetData("sync219") as float[]; var turned = fresh == 1 || kept == null || kept.Length != rot.Count ? new float[rot.Count] : kept; System.AppDomain.CurrentDomain.SetData("sync219", turned); for (int i = 0; i < rot.Count; i++) last[i] = rel(i);
var worst = new float[trains.Count]; var far = new float[trains.Count];
var was = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script;
try { for (int s = 0; s < n; s++) { fix.Invoke(inst, null); Physics.Simulate(Time.fixedDeltaTime);
  for (int i = 0; i < rot.Count; i++) { if (rot[i].rb == null) continue; var q = rel(i); var d = Quaternion.Inverse(last[i]) * q; float an; Vector3 ab; d.ToAngleAxis(out an, out ab); if (an > 180f) an -= 360f; if (!float.IsNaN(ab.x) && !float.IsInfinity(ab.x)) turned[i] += an * Vector3.Dot(ab, rot[i].ax.normalized); last[i] = q; }
  for (int t = 0; t < trains.Count; t++) { float lo = float.MaxValue, hi = float.MinValue; for (int i = 0; i < rot.Count; i++) if (rot[i].t == t && Mathf.Abs(rot[i].k) > 1e-5f) { var v = turned[i] / rot[i].k; lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); far[t] = Mathf.Max(far[t], Mathf.Abs(turned[i])); } if (hi - lo > worst[t]) worst[t] = hi - lo; } } }
finally { Physics.simulationMode = was; }
var sb = new System.Text.StringBuilder("lift motors " + lifts.Count + "\n");
for (int t = 0; t < trains.Count; t++) { var tr = trains[t]; int ms = ((System.Collections.ICollection)tr.GetType().GetField("motors", F).GetValue(tr)).Count; sb.Append("train " + t + " motors " + ms + " byJoint " + tr.GetType().GetField("byJoint", F).GetValue(tr) + " out of step " + worst[t].ToString("F2") + " turned " + far[t].ToString("F0") + " :: " + string.Join("  ", Enumerable.Range(0, rot.Count).Where(i => rot[i].t == t).Select(i => "m" + rot[i].rb.mass.ToString("F3") + "/m" + (rot[i].fr != null ? rot[i].fr.mass.ToString("F3") : "-") + " k" + rot[i].k.ToString("F2") + " " + turned[i].ToString("F1"))) + "\n"); }
return sb.ToString() + Protobot.Motion.Sandbox.GearLinksText();
