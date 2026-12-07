var part = Protobot.Tools.SelectTool.SelectedPart;
var parts = new System.Collections.Generic.List<GameObject>();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy) parts.Add(p);
var mech = Protobot.Motion.Linkage.Analyze(parts);
Protobot.Motion.Linkage.Body body = null; foreach (var b in mech.bodies) if (b.objects.Contains(part)) body = b;
if (body == null) return "no body of " + parts.Count;
var pins = 0; foreach (var p in mech.pins) if (p.a == body || p.b == body) pins++;
var big = 0; foreach (var b in mech.bodies) big = Mathf.Max(big, b.objects.Count);
return "grounded " + Protobot.Motion.Linkage.IsGrounded(part) + " body n" + body.objects.Count + " g" + body.grounded + " pins " + pins + " biggest " + big + " bodies " + mech.bodies.Count;
