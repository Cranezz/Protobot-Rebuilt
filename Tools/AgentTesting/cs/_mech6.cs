// The open build's linkage: bodies (part count, main parts, middle), pins (bodies joined, point, axis), joints, motors.
var parts = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy) parts.Add(p);
var m = Protobot.Motion.Linkage.Analyze(parts);
var sb = new System.Text.StringBuilder();
sb.AppendLine("parts " + parts.Count + " bodies " + m.bodies.Count + " pins " + m.pins.Count);
for (int i = 0; i < m.bodies.Count; i++) {
  var b = m.bodies[i]; var names = new System.Collections.Generic.Dictionary<string,int>();
  foreach (var o in b.objects) { var so = o.GetComponent<Protobot.SavedObject>(); var id = so != null ? so.id : o.name; var k = id.Split('-')[0]; names[k] = names.TryGetValue(k, out var n) ? n + 1 : 1; }
  var list = new System.Collections.Generic.List<string>(); foreach (var kv in names) list.Add(kv.Key + "x" + kv.Value);
  sb.AppendLine("B" + i + (b.grounded ? " G" : "") + " n" + b.objects.Count + " c" + b.center.ToString("F1") + " " + string.Join(",", list));
}
foreach (var pin in m.pins) sb.AppendLine("pin B" + m.bodies.IndexOf(pin.a) + "-B" + m.bodies.IndexOf(pin.b) + " at " + pin.point.ToString("F2") + " axis " + pin.axis.ToString("F2"));
int joints = 0; foreach (var p in parts) if (Protobot.Motion.Linkage.IsJoint(p)) joints++;
sb.AppendLine("joint screws " + joints);
foreach (var md in Protobot.Motion.MotorDrive.All) { if (md == null) continue; var body = m.bodyOf.TryGetValue(md.gameObject, out var bb) ? m.bodies.IndexOf(bb) : -1; sb.AppendLine("motor " + md.name + " body B" + body + " at " + md.transform.position.ToString("F1")); }
System.IO.File.WriteAllText("Temp/mech6.txt", sb.ToString());
return "ok " + m.bodies.Count;
