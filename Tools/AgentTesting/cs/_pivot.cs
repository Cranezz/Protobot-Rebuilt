// (Play) Temp/pivot.txt "X,Y,Z DEG": the part whose middle is nearest X,Y,Z, its pivot (TurnDrag.PivotOf), then a turn of DEG in 1-degree steps through TurnDrag's joint/rotor turning; pin gaps and low parts after.
var a = System.IO.File.ReadAllText("Temp/pivot.txt").Trim().Split(' ');
var v = a[0].Split(','); var at = new Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2]));
var deg = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
GameObject part = null; var bd = 1e9f;
var parts = new System.Collections.Generic.List<GameObject>();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy) parts.Add(p);
foreach (var p in parts) { var rs = p.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); var d = (b.center - at).magnitude; if (d < bd) { bd = d; part = p; } }
var td = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.TurnDrag>(FindObjectsInactive.Include);
var T = typeof(Protobot.Motion.TurnDrag); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
var sw = System.Diagnostics.Stopwatch.StartNew();
var target = T.GetMethod("PivotOf", F).Invoke(null, new object[] { part });
var pivotMs = sw.ElapsedMilliseconds;
if (target == null) return part.name + " at " + bd.ToString("F2") + ": no pivot";
var TT = target.GetType();
System.Func<string, string> Fld = n => { var o = TT.GetField(n).GetValue(target); return o == null ? null : o.ToString(); };
var info = part.name + " kind " + Fld("kind") + " center " + ((Vector3)TT.GetField("center").GetValue(target)).ToString("F2") + " axis " + ((Vector3)TT.GetField("axis").GetValue(target)).ToString("F2") + " ring " + Fld("ring") + " (" + pivotMs + " ms)";
var starts = new System.Collections.Generic.Dictionary<Transform, Vector3>(); foreach (var p in parts) starts[p.transform] = p.transform.position;
var mech = Protobot.Motion.Linkage.Analyze(parts);
var marks = new System.Collections.Generic.List<(Transform ta, Vector3 la, Transform tb, Vector3 lb)>();
foreach (var pin in mech.pins) { var oa = pin.a.objects[0].transform; var ob = pin.b.objects[0].transform; marks.Add((oa, oa.InverseTransformPoint(pin.point), ob, ob.InverseTransformPoint(pin.point))); }
var kind = Fld("kind"); var got = 0f; sw.Restart();
if (kind == "Joint") {
  T.GetMethod("BeginJoint", F).Invoke(td, new object[] { target });
  for (var k = 0; k < (int)Mathf.Abs(deg); k++) got += (float)T.GetMethod("TurnJoint", F).Invoke(td, new object[] { target, Mathf.Sign(deg) });
  T.GetMethod("EndJoint", F).Invoke(td, null);
}
var worst = 0f; var bad = 0;
foreach (var m in marks) { var g = (m.ta.TransformPoint(m.la) - m.tb.TransformPoint(m.lb)).magnitude; worst = Mathf.Max(worst, g); if (g > 0.05f) bad++; }
var low = 0; var lowAll = 0; var moved = 0; foreach (var kv in starts) { if (kv.Key == null) continue; var mv = (kv.Key.position - kv.Value).magnitude > 0.05f; if (mv) moved++; if (kv.Value.y < 3f) { lowAll++; if (mv) low++; } }
return info + " | turned " + got.ToString("F1") + " in " + sw.ElapsedMilliseconds + " ms, moved " + moved + " low moved " + low + "/" + lowAll + " worst gap " + worst.ToString("F3") + " open " + bad + " part now " + part.transform.position.ToString("F2");
