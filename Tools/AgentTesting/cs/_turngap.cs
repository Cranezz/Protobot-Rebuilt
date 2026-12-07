// (Play) Temp/turngap.txt "ROTOR DEG": turns that rotor's system DEG (1 degree a step) as TurnDrag does, then each pin's gap
var a = System.IO.File.ReadAllText("Temp/turngap.txt").Trim().Split(' ');
var all = Protobot.Motion.GearTrain.Current();

System.Func<System.Collections.Generic.List<Protobot.Motion.Rotor>, string, Protobot.Motion.Rotor> Pick = (rs, key) => {
  if (!key.StartsWith("@")) return rs[int.Parse(key)];
  var v = key.Substring(1).Split(','); var at = new Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2]));
  Protobot.Motion.Rotor best = null; var bd = 1e9f;
  foreach (var x in rs) { if (x.shaft == null) continue; var d = (x.shaft.transform.position - at).magnitude; if (d < bd) { bd = d; best = x; } }
  return best; };
var r = Pick(all, a[0]); var deg = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
var parts = new System.Collections.Generic.List<GameObject>();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy) parts.Add(p);
var mech = Protobot.Motion.Linkage.Analyze(parts);
var marks = new System.Collections.Generic.List<(Transform ta, Vector3 la, Transform tb, Vector3 lb)>();
foreach (var pin in mech.pins) { var oa = pin.a.objects[0].transform; var ob = pin.b.objects[0].transform; marks.Add((oa, oa.InverseTransformPoint(pin.point), ob, ob.InverseTransformPoint(pin.point))); }
var s = Protobot.Motion.GearTrain.SystemOf(r, all);
var run = Protobot.Motion.MotorRunner.Begin(s, null, out var refusal);
if (run == null) return "refused " + refusal;
var starts = new System.Collections.Generic.Dictionary<Transform, Vector3>(); foreach (var p in parts) starts[p.transform] = p.transform.position;
var got = 0f; var sw = System.Diagnostics.Stopwatch.StartNew();
for (var k = 0; k < (int)Mathf.Abs(deg); k++) got += Protobot.Motion.MotorRunner.Apply(run, Mathf.Sign(deg));
Protobot.Motion.MotorRunner.End(run);
var worst = 0f; var bad = 0; var sb = new System.Text.StringBuilder();
for (var i = 0; i < marks.Count; i++) {
    var m = marks[i]; var gap = (m.ta.TransformPoint(m.la) - m.tb.TransformPoint(m.lb)).magnitude;
    worst = Mathf.Max(worst, gap);
    if (gap > 0.05f) { bad++; sb.Append("  pin " + i + " gap " + gap.ToString("F2") + " " + m.ta.name + m.ta.position.ToString("F1") + " moved " + (starts.ContainsKey(m.ta) ? (m.ta.position - starts[m.ta]).magnitude.ToString("F1") : "?") + " / " + m.tb.name + m.tb.position.ToString("F1") + " moved " + (starts.ContainsKey(m.tb) ? (m.tb.position - starts[m.tb]).magnitude.ToString("F1") : "?") + "\n"); }
}
var info = Protobot.Motion.MotorRunner.LoopInfo + " rotor " + (r.shaft ? r.shaft.name + r.shaft.transform.position.ToString("F1") : "-") + " runparts " + run.parts.Count; var movedN = 0; foreach (var kv in starts) if (kv.Key != null && (kv.Key.position - kv.Value).magnitude > 0.05f) movedN++; var low = 0; var lowAll = 0; foreach (var kv in starts) if (kv.Key != null && kv.Value.y < 3f) { lowAll++; if ((kv.Key.position - kv.Value).magnitude > 0.05f) low++; } info += " low moved " + low + "/" + lowAll; info += " moved " + movedN + " joints " + System.Linq.Enumerable.Count(parts, Protobot.Motion.Linkage.IsJoint);
foreach (var pin in mech.pins) { }
return info + " | turned " + got.ToString("F1") + " in " + sw.ElapsedMilliseconds + " ms; bodies " + mech.bodies.Count + " pins " + mech.pins.Count + " worst gap " + worst.ToString("F3") + " open " + bad + "\n" + sb;
