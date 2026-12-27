// (Play, Simulate on) every joint of the light bodies: what kind, to what, how stiff
var S = typeof(Protobot.Motion.Sandbox); var fi = S.GetField("bodyOf", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var sb = UnityEngine.Object.FindObjectsByType<Protobot.Motion.Sandbox>(FindObjectsSortMode.None).First(x => ((System.Collections.IDictionary)fi.GetValue(x)).Count > 0);
var names = new Dictionary<Rigidbody, string>(); var cnt = new Dictionary<Rigidbody, int>();
foreach (System.Collections.DictionaryEntry e in (System.Collections.IDictionary)fi.GetValue(sb)) { var rb = (Rigidbody)e.Value.GetType().GetField("rb").GetValue(e.Value); var g = (GameObject)e.Key; if (rb == null || g == null) continue; if (!names.ContainsKey(rb)) { names[rb] = g.name.Replace("(Clone)", ""); cnt[rb] = 0; } cnt[rb]++; }
System.Func<Rigidbody, string> N = r => r == null ? "world" : (names.TryGetValue(r, out var n) ? n + "x" + cnt[r] : r.name) + " m" + r.mass.ToString("F3") + "@" + r.worldCenterOfMass.ToString("F1");
var t = "";
foreach (var rb in names.Keys.OrderBy(r => r.worldCenterOfMass.x)) { t += N(rb) + " inertia " + rb.inertiaTensor.ToString("F3") + " it " + rb.solverIterations + "/" + rb.solverVelocityIterations + "\n";
 foreach (var j in rb.GetComponents<Joint>()) t += "    " + j.GetType().Name + " -> " + N(j.connectedBody) + (j is ConfigurableJoint c ? " x" + c.xMotion + " y" + c.yMotion + " z" + c.zMotion + " ang " + c.angularXMotion + "/" + c.angularYMotion + " lim " + c.linearLimit.limit.ToString("F2") + " spring " + c.linearLimitSpring.spring.ToString("F0") + " drive " + c.xDrive.positionSpring.ToString("F0") + "/" + c.xDrive.positionDamper.ToString("F2") : "") + " massScale " + j.massScale + "/" + j.connectedMassScale + " pre " + j.enablePreprocessing + " col " + j.enableCollision + "\n"; }
return t;
