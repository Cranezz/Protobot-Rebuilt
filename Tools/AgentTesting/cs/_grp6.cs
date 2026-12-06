// The connected group of the part nearest P (Temp/grp6.txt "X Y Z"): size, shafts in it, and MakePlan's mechanism.
var a = System.IO.File.ReadAllText("Temp/grp6.txt").Trim().Split(' ');
var at = new UnityEngine.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2]));
UnityEngine.GameObject best = null; float bd = 1e9f;
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) { if (p == null) continue; var r = p.GetComponent<UnityEngine.Renderer>(); if (r == null || p.GetComponent<Protobot.Screw>() != null) continue; var d = (r.bounds.ClosestPoint(at) - at).magnitude; if (d < bd) { bd = d; best = p; } }
var group = Protobot.ConnectedObjExtensions.GetConnectedObjects(best, true);
var shafts = new System.Collections.Generic.List<string>();
foreach (var o in group) if (o.GetComponent<Protobot.Shaft>() != null) shafts.Add(o.name + "@" + o.transform.position.ToString("F1"));
var plan = Protobot.Motion.Linkage.MakePlan(best, group);
return best.name + " group " + group.Count + " shafts " + string.Join(",", shafts) + (plan == null ? " no plan" : " bodies " + plan.mechanism.bodies.Count + " pins " + plan.mechanism.pins.Count + " constrained " + plan.constrained);
