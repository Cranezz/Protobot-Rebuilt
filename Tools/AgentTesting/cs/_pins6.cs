// (Play) lists the linkage bodies of rotor 0's system (size, box middle, pins) as MotorRunner sees them
var sys = Protobot.Motion.GearTrain.Current();

System.Func<System.Collections.Generic.List<Protobot.Motion.Rotor>, string, Protobot.Motion.Rotor> Pick = (rs, key) => {
  if (!key.StartsWith("@")) return rs[int.Parse(key)];
  var v = key.Substring(1).Split(','); var at = new Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2]));
  Protobot.Motion.Rotor best = null; var bd = 1e9f;
  foreach (var x in rs) { if (x.shaft == null) continue; var d = (x.shaft.transform.position - at).magnitude; if (d < bd) { bd = d; best = x; } }
  return best; };
var rotors = sys; var r0 = Pick(sys, System.IO.File.ReadAllText("Temp/turngap.txt").Trim().Split(' ')[0]);
var sb = new System.Text.StringBuilder();
var group = new System.Collections.Generic.HashSet<GameObject>();
foreach (var p in r0.parts) if (p != null) group.UnionWith(Protobot.ConnectedObjExtensions.GetConnectedObjects(p, true));
var mech = Protobot.Motion.Linkage.Analyze(group);
var i = 0;
foreach (var b in mech.bodies) {
  var bs = new Bounds(); var first = true;
  foreach (var o in b.objects) foreach (var r in o.GetComponentsInChildren<Renderer>()) { if (first) { bs = r.bounds; first = false; } else bs.Encapsulate(r.bounds); }
  sb.AppendLine("B" + (i++) + " n" + b.objects.Count + " g" + b.grounded + " mid " + bs.center.ToString("0.0") + " size " + bs.size.ToString("0.0") + " pins " + System.Linq.Enumerable.Count(mech.pins, p => p.a == b || p.b == b) + " " + string.Join(",", System.Linq.Enumerable.Select(System.Linq.Enumerable.Take(b.objects, 3), o => o.name)));
}
foreach (var pin in mech.pins) { var ia = mech.bodies.IndexOf(pin.a); var ib = mech.bodies.IndexOf(pin.b); if (pin.a.objects.Count < 5 && pin.b.objects.Count < 5) continue; sb.AppendLine("pin B" + ia + "-B" + ib + " at " + pin.point.ToString("0.00") + " axis " + pin.axis.ToString("0.00")); }
return sb.ToString();
