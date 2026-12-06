var a = System.IO.File.ReadAllText("Temp/grp6.txt").Trim().Split(' ');
var at = new UnityEngine.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2]));
UnityEngine.GameObject best = null; float bd = 1e9f;
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) { if (p == null) continue; var r = p.GetComponent<UnityEngine.Renderer>(); if (r == null || p.GetComponent<Protobot.Screw>() != null) continue; var d = (r.bounds.ClosestPoint(at) - at).magnitude; if (d < bd) { bd = d; best = p; } }
var group = Protobot.ConnectedObjExtensions.GetConnectedObjects(best, true);
var m = Protobot.Motion.Linkage.Analyze(group);
var sb = new System.Text.StringBuilder();
foreach (var o in group) { var so = o.GetComponent<Protobot.SavedObject>(); if (so == null || !so.id.StartsWith("ANGL-1x1-22")) continue; var b = m.bodyOf[o]; sb.Append(" uid" + so.uid + " body" + m.bodies.IndexOf(b) + " n" + b.objects.Count + " pos " + o.transform.position.ToString("F1") + " rot " + o.transform.eulerAngles.ToString("F0")); }
return sb.ToString();
