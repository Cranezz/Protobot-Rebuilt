// (Play, simulating) every body of 0.03 kg or more: mass, height over the base, sideways place over the base, speed; the ropes' text
var all = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(b => !b.isKinematic).OrderByDescending(b => b.mass).ToList();
if (all.Count == 0) return "no bodies (not simulating)";
var sb = new System.Text.StringBuilder("base " + all[0].worldCenterOfMass.ToString("F1") + " up " + all[0].transform.up.y.ToString("F2"));
var full = System.IO.File.Exists("Temp/lift219full.txt");
foreach (var rb in all.Skip(1).Where(b => b.mass >= 0.03f)) { var d = all[0].transform.InverseTransformDirection(rb.worldCenterOfMass - all[0].worldCenterOfMass); sb.Append(" | m" + rb.mass.ToString("F3") + " h" + d.y.ToString("F1") + (full ? " x" + d.x.ToString("F1") + " z" + d.z.ToString("F1") : "") + " v" + rb.linearVelocity.magnitude.ToString("F0")); }
var f = all.OrderByDescending(b => b.linearVelocity.magnitude).First();
sb.Append(" | fastest m" + f.mass.ToString("F3") + " " + f.linearVelocity.magnitude.ToString("F0") + " in/s");
foreach (var s in Protobot.Motion.Sandbox.Strings()) sb.Append(" | walls slack " + s.slack.ToString("F2") + " pull " + s.tension.ToString("F0") + " peak " + s.peak.ToString("F0") + (s.broken ? " BROKEN" : ""));
if (full) { sb.Append("\n" + Protobot.Motion.Sandbox.CascadeRopesText()); foreach (var i in Protobot.Motion.Sandbox.Interlocks) sb.Append("interlock " + i.a.name + "-" + i.b.name + " " + i.down.ToString("F1") + "/" + i.up.ToString("F1") + "\n"); }
return sb.ToString();
