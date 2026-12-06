// Temp/body6.txt "X Y Z": the body holding the part nearest that point: every part (id, uid, bounds), and screws (joint or tight) with the parts they hold.
var a = System.IO.File.ReadAllText("Temp/body6.txt").Trim().Split(' ');
var at = new UnityEngine.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2]));
var parts = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy) parts.Add(p);
var m = Protobot.Motion.Linkage.Analyze(parts);
UnityEngine.GameObject best = null; float bd = 1e9f;
foreach (var p in parts) { var r = p.GetComponent<UnityEngine.Renderer>(); if (r == null) continue; var d = (r.bounds.ClosestPoint(at) - at).magnitude + (p.GetComponent<Protobot.Screw>() != null ? 5 : 0); if (d < bd) { bd = d; best = p; } }
var body = m.bodyOf[best];
var sb = new System.Text.StringBuilder();
sb.AppendLine("body of " + best.name + " B" + m.bodies.IndexOf(body) + " n" + body.objects.Count);
foreach (var o in body.objects) {
  var so = o.GetComponent<Protobot.SavedObject>(); var r = o.GetComponent<UnityEngine.Renderer>();
  var line = (so != null ? so.id : o.name) + " " + (r != null ? r.bounds.min.ToString("F1") + ".." + r.bounds.max.ToString("F1") : "");
  if (o.GetComponent<Protobot.Screw>() != null) {
    line += Protobot.Motion.Linkage.IsJoint(o) ? " JOINT" : " tight";
    var hd = o.GetComponentInChildren<Protobot.HoleDetector>();
    if (hd != null) { var held = new System.Collections.Generic.List<string>(); foreach (var h in hd.holes) { if (h == null) continue; var pp = h.GetComponentInParent<Protobot.SavedObject>(); if (pp != null) held.Add(pp.id.Split('-')[0] + "#" + pp.uid); } line += " holds " + string.Join(",", held); }
  }
  if (so != null) line += " uid " + so.uid;
  sb.AppendLine(line);
}
System.IO.File.WriteAllText("Temp/body6out.txt", sb.ToString());
return "ok";
