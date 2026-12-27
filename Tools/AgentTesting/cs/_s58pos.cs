// (Play, simulating) #58: the heaviest body's place (the robot's base), the stage's height along it (the report's 0.137 kg stage, else the
// second heaviest body), the fastest body, each string's posts' heights
// and the cascade ropes' lengths and pulls.
var all = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(b => !b.isKinematic).OrderByDescending(b => b.mass).ToList();
float fast = 0f; string fn = "";
foreach (var rb in all) { var v = rb.linearVelocity.magnitude; if (v > fast) { fast = v; fn = rb.name + " m" + rb.mass.ToString("F3") + " w " + rb.angularVelocity.magnitude.ToString("F0"); } }
var sb = new System.Text.StringBuilder("base " + all[0].worldCenterOfMass.ToString("F2") + " up " + all[0].transform.up.ToString("F2") + " stage up " + (all.Count > 1 ? Vector3.Dot((all.FirstOrDefault(b => Mathf.Abs(b.mass - 0.137f) < 0.002f) ?? all[1]).worldCenterOfMass - all[0].worldCenterOfMass, all[0].transform.up).ToString("F2") : "-") + " fastest " + fast.ToString("F0") + " in/s " + fn);
foreach (var l in Protobot.Motion.StringLine.All) if (l != null) sb.Append(" | posts y " + string.Join(" ", l.nodes.Select(n => n.post.Center.y.ToString("F2"))));
sb.Append(" | " + Protobot.Motion.Sandbox.CascadeRopesText().Replace('\n', ' '));
foreach (var s in Protobot.Motion.Sandbox.Strings()) sb.Append(" | walls: pull " + s.tension.ToString("F1") + " peak " + s.peak.ToString("F1"));
return sb.ToString();
