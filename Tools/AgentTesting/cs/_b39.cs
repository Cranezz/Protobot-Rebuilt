// (Play, a build open) issue #39: a chain first stage + continuous string lift. Temp/b39.txt: "motors" (each motor: side,
// keys, place) / "hold K" (holds key K as the player would: Controls.TestHeld) / "free" (lets every held key go, motors 0)
// / "read" (lift stage heights, fastest bodies, the strings) / "old" / "new" (Sandbox.CascadeManyOff on / off: before Simulate).
var cmd = System.IO.File.ReadAllText("Temp/b39.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
if (cmd[0] == "motors") {
    foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null)
        sb.Append(m.name + " @" + m.transform.position.ToString("F2") + " side '" + Protobot.Motion.Controls.Side(m.gameObject) + "' fwd " + Protobot.Motion.Controls.ForwardKey(m.gameObject) + " rev " + Protobot.Motion.Controls.ReverseKey(m.gameObject) + "\n");
    return sb.ToString();
}
if (cmd[0] == "free") { Protobot.Motion.Controls.TestHeld.Clear(); foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null) m.Manual = 0f; return "free"; }
if (cmd[0] == "old" || cmd[0] == "new") { typeof(Protobot.Motion.Sandbox).GetField("CascadeManyOff", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, cmd[0] == "old"); return "CascadeManyOff " + (cmd[0] == "old"); }
if (cmd[0] == "hold") { Protobot.Motion.Controls.TestHeld.Clear(); Protobot.Motion.Controls.TestHeld.Add((UnityEngine.InputSystem.Key)System.Enum.Parse(typeof(UnityEngine.InputSystem.Key), cmd[1])); return "holding " + cmd[1]; }
var bodies = new System.Collections.Generic.List<Rigidbody>();
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (rb.gameObject.layer == 16 && !rb.isKinematic) bodies.Add(rb);
bodies.Sort((a, b) => b.linearVelocity.magnitude.CompareTo(a.linearVelocity.magnitude));
sb.Append("t " + Time.time.ToString("0.00") + " fastest:");
for (int i = 0; i < Mathf.Min(4, bodies.Count); i++) sb.Append(" " + bodies[i].name + " m" + bodies[i].mass.ToString("F3") + " v" + bodies[i].linearVelocity.magnitude.ToString("0.0") + " w" + (bodies[i].angularVelocity.magnitude * Mathf.Rad2Deg).ToString("0"));
sb.Append("\nheights:");
bodies.Sort((a, b) => b.mass.CompareTo(a.mass));
foreach (var rb in bodies) if (rb.mass > 0.03f) sb.Append(" " + rb.mass.ToString("F3") + ":" + rb.worldCenterOfMass.y.ToString("F2"));
sb.Append("\n");
foreach (var line in Protobot.Motion.StringLine.All) if (line != null) sb.Append("rope " + (line.broken ? "BROKEN " : "") + line.Describe().Replace('\n', ' ') + "\n");
return sb.ToString();
