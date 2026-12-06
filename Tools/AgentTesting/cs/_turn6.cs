// Build mode: ground the biggest body, turn the body holding the part nearest P (Temp/turn6.txt "X Y Z DEG [undo]") about its ground pin by DEG, Follow, report each pin's gap. "undo" puts every body back.
var a = System.IO.File.ReadAllText("Temp/turn6.txt").Trim().Split(' ');
var at = new UnityEngine.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2])); float deg = float.Parse(a[3]);
var parts = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy) parts.Add(p);
UnityEngine.GameObject seed = null; float sd = 1e9f;
foreach (var p in parts) { var r = p.GetComponent<UnityEngine.Renderer>(); if (r == null || p.GetComponent<Protobot.Screw>() != null) continue; var d = (r.bounds.ClosestPoint(at) - at).magnitude; if (d < sd) { sd = d; seed = p; } }
var m = Protobot.Motion.Linkage.Analyze(Protobot.ConnectedObjExtensions.GetConnectedObjects(seed, true));
parts = new System.Collections.Generic.List<UnityEngine.GameObject>(m.bodyOf.Keys);
Protobot.Motion.Linkage.Body ground = null; foreach (var b in m.bodies) if (ground == null || b.objects.Count > ground.objects.Count) ground = b;
ground.grounded = true;
UnityEngine.GameObject best = null; float bd = 1e9f;
foreach (var p in parts) { var r = p.GetComponent<UnityEngine.Renderer>(); if (r == null || p.GetComponent<Protobot.Screw>() != null) continue; var d = (r.bounds.ClosestPoint(at) - at).magnitude; if (d < bd) { bd = d; best = p; } }
var body = m.bodyOf[best];
Protobot.Motion.Linkage.Pin gp = null;
foreach (var pin in m.pins) { if (pin.a != body && pin.b != body) continue; var other = pin.Other(body); bool toGround = other == ground; if (!toGround) foreach (var q in m.pins) if ((q.a == other || q.b == other) && q.Other(other) == ground) toGround = true; if (toGround) gp = pin; }
if (gp == null) return "no ground pin for " + best.name;
int times = a.Length > 4 ? int.Parse(a[4]) : 1; long slowest = 0; int stepsTotal = 0; var sw = System.Diagnostics.Stopwatch.StartNew();
for (int t = 0; t < times; t++) { var one = System.Diagnostics.Stopwatch.StartNew(); body.TurnAbout(body.Map(gp.point), body.turn * gp.axis, deg / times); Protobot.Motion.Linkage.Follow(m, new[] { body }); slowest = System.Math.Max(slowest, one.ElapsedMilliseconds); stepsTotal += Protobot.Motion.Linkage.LastRelax.passes; }

float worst = 0; var sb = new System.Text.StringBuilder();
foreach (var pin in m.pins) { var d = (pin.a.Map(pin.point) - pin.b.Map(pin.point)).magnitude; if (d > worst) worst = d; if (d > 0.05f) sb.Append(" " + pin.point.ToString("F1") + ":" + d.ToString("F2")); }
return sw.ElapsedMilliseconds + " ms total, slowest " + slowest + " ms, GN steps " + stepsTotal + " " + Protobot.Motion.Linkage.RelaxInfo + " relax " + Protobot.Motion.Linkage.LastRelax.passes + " passes " + Protobot.Motion.Linkage.LastRelax.gap.ToString("F3") + " turned " + best.name + " B" + m.bodies.IndexOf(body) + " worst gap " + worst.ToString("F2") + sb;
