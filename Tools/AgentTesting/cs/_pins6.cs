// While simulating: for each build joint (Linkage pin), how far apart its point is on the two bodies now, and which sim rigidbody each is.
var parts = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null) parts.Add(p);
var m = Protobot.Motion.Linkage.Analyze(parts);
var sb = new System.Text.StringBuilder(); float worst = 0;
foreach (var pin in m.pins) {
  UnityEngine.GameObject pa = null, pb = null;
  foreach (var o in pin.a.objects) if (Protobot.Motion.Sandbox.BodyOf(o) != null) { pa = o; break; }
  foreach (var o in pin.b.objects) if (Protobot.Motion.Sandbox.BodyOf(o) != null) { pb = o; break; }
  if (pa == null || pb == null) { sb.AppendLine("pin " + pin.point.ToString("F2") + " no sim body " + (pa == null) + (pb == null)); continue; }
  var qa = Protobot.Motion.Sandbox.SimPoint(pa, pin.point); var qb = Protobot.Motion.Sandbox.SimPoint(pb, pin.point);
  var ra = Protobot.Motion.Sandbox.BodyOf(pa); var rb = Protobot.Motion.Sandbox.BodyOf(pb);
  var d = (qa - qb).magnitude; worst = UnityEngine.Mathf.Max(worst, d);
  sb.AppendLine("pin " + pin.point.ToString("F2") + " gap " + d.ToString("F2") + (ra == rb ? " SAME BODY" : "") + " " + pa.name + "|" + pb.name);
}
System.IO.File.WriteAllText("Temp/pins6.txt", sb.ToString());
return "worst " + worst.ToString("F2");
