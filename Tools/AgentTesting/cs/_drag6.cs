// A real Transform-tool turn through MovementManager. Temp/drag6.txt: "BX BY BZ  GX GY GZ  DEG [noground]":
// selects the part nearest B, grounds the part nearest G, turns B's part DEG (1 deg a frame, LateUpdate run by hand),
// then reports every joint's gap measured on the parts themselves (points recorded on them before the turn).
var a = System.IO.File.ReadAllText("Temp/drag6.txt").Trim().Split(new[] { (char)32 }, System.StringSplitOptions.RemoveEmptyEntries);
System.Func<int, UnityEngine.Vector3> V = i => new UnityEngine.Vector3(float.Parse(a[i]), float.Parse(a[i + 1]), float.Parse(a[i + 2]));
float deg = float.Parse(a[6]); bool ground = !(a.Length > 7 && a[7] == "noground");
System.Func<UnityEngine.Vector3, UnityEngine.GameObject> Near = at => { UnityEngine.GameObject best = null; float bd = 1e9f; foreach (var p in Protobot.PartsManager.FindLoadedObjects()) { if (p == null || !p.activeInHierarchy) continue; var r = p.GetComponent<UnityEngine.Renderer>(); if (r == null || p.GetComponent<Protobot.Screw>() != null) continue; var d = (r.bounds.ClosestPoint(at) - at).magnitude; if (d < bd) { bd = d; best = p; } } return best; };
var bar = Near(V(0)); var basePart = Near(V(3));
if (ground) Protobot.Motion.Linkage.SetGrounded(basePart, true);
var group = Protobot.ConnectedObjExtensions.GetConnectedObjects(bar, true);
var mech = Protobot.Motion.Linkage.Analyze(group);
var marks = new System.Collections.Generic.List<(UnityEngine.Transform ta, UnityEngine.Vector3 la, UnityEngine.Transform tb, UnityEngine.Vector3 lb)>();
foreach (var pin in mech.pins) { var oa = pin.a.objects[0].transform; var ob = pin.b.objects[0].transform; marks.Add((oa, oa.InverseTransformPoint(pin.point), ob, ob.InverseTransformPoint(pin.point))); }
var mgr = GameObject.Find("Primary Selection Manager").GetComponent<Protobot.SelectionSystem.SelectionManager>();
Protobot.Interface.ToolRail.Select("Transform");
mgr.SetCurrent(new Protobot.SelectionSystem.ObjectSelection { gameObject = bar });
Protobot.MovementManager mm = null;
foreach (var m in UnityEngine.Object.FindObjectsByType<Protobot.MovementManager>(FindObjectsSortMode.None)) if (m.MovingObj == bar) mm = m;
if (mm == null) return "no movement manager for " + bar.name;
var late = typeof(Protobot.MovementManager).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var upd = typeof(Protobot.MovementManager).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var startRot = bar.transform.rotation;
var sw = System.Diagnostics.Stopwatch.StartNew(); long slowest = 0;
mm.StartContinuous();
for (int k = 1; k <= (int)System.Math.Abs(deg); k++) {
  var one = System.Diagnostics.Stopwatch.StartNew();
  mm.RotateTo(UnityEngine.Quaternion.AngleAxis(System.Math.Sign(deg) * k, UnityEngine.Vector3.forward) * startRot);
  late.Invoke(mm, null);
  slowest = System.Math.Max(slowest, one.ElapsedMilliseconds);
}
mm.StopContinuous();
upd.Invoke(mm, null);
float worst = 0; int over = 0;
foreach (var mk in marks) { if (mk.ta == null || mk.tb == null) continue; var d = (mk.ta.TransformPoint(mk.la) - mk.tb.TransformPoint(mk.lb)).magnitude; worst = UnityEngine.Mathf.Max(worst, d); if (d > 0.01f) over++; }
var turned = UnityEngine.Quaternion.Angle(startRot, bar.transform.rotation);
if (ground) Protobot.Motion.Linkage.SetGrounded(basePart, false);
return "bar " + bar.name + " turned " + turned.ToString("F1") + " in " + sw.ElapsedMilliseconds + " ms (slowest frame " + slowest + ") pins " + marks.Count + " worst gap " + worst.ToString("F3") + " over 0.01: " + over + " relax " + Protobot.Motion.Linkage.LastRelax.passes + "/" + Protobot.Motion.Linkage.LastRelax.gap.ToString("F3");
