// (Play, simulating) each gear joint: b's turn against a's times the ratio (the slip in degrees at b), and the heights of the 6 heaviest bodies over the base
var F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var T = typeof(Protobot.Motion.Sandbox);
var inst = T.GetField("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null); var sb = new System.Text.StringBuilder();
foreach (var g in (System.Collections.IEnumerable)T.GetField("gearLinks", F).GetValue(inst)) { var G = g.GetType(); float A = (float)G.GetField("turnedA").GetValue(g) * Mathf.Rad2Deg, B = (float)G.GetField("turnedB").GetValue(g) * Mathf.Rad2Deg, r = (float)G.GetField("ratio").GetValue(g); sb.Append("[" + r.ToString("F2") + ": " + A.ToString("F1") + "/" + B.ToString("F1") + " slip " + (B - A * r).ToString("F2") + "] "); }
var all = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(b => !b.isKinematic).OrderByDescending(b => b.mass).ToList();
sb.Append(" h " + string.Join(" ", all.Skip(1).Take(3).Select(b => (b.worldCenterOfMass.y - all[0].worldCenterOfMass.y).ToString("F1"))) + " up " + (all[0].rotation * Vector3.up).y.ToString("F2") + " fast " + all.Max(b => b.linearVelocity.magnitude).ToString("F0"));
return sb.ToString();
