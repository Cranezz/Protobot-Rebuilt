// (Play, a game running) Temp/pinstuck.txt: "hold W I" (keys held through Controls.TestHeld), "let", "check" (every
// game piece's colliders against the robot's (layer 16): pairs sunk over 0.05", the deepest, which robot collider)
var a = System.IO.File.ReadAllText("Temp/pinstuck.txt").Trim().Split(' ');
if (a[0] == "hold") { foreach (var k in a.Skip(1)) Protobot.Motion.Controls.TestHeld.Add((UnityEngine.InputSystem.Key)System.Enum.Parse(typeof(UnityEngine.InputSystem.Key), k)); return "holding " + string.Join(",", Protobot.Motion.Controls.TestHeld); }
if (a[0] == "let") { Protobot.Motion.Controls.TestHeld.Clear(); return "let go"; }
var pieces = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 18).ToList();
var robot = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.gameObject.layer == 16 && c.enabled && !c.isTrigger).ToList();
var sb = new System.Text.StringBuilder();
int sunk = 0; float deepest = 0f; string where = "";
var pieceSunk = new System.Collections.Generic.Dictionary<Rigidbody, float>();
foreach (var body in pieces) {
    foreach (var pc in body.GetComponentsInChildren<Collider>()) {
        if (!pc.enabled || pc.isTrigger) continue;
        var near = Physics.OverlapBox(pc.bounds.center, pc.bounds.extents + Vector3.one * 0.05f, Quaternion.identity, 1 << 16);
        foreach (var rc in near) {
            if (rc.isTrigger) continue;
            if (Physics.ComputePenetration(pc, pc.transform.position, pc.transform.rotation, rc, rc.transform.position, rc.transform.rotation, out var dir, out var dist) && dist > 0.05f) {
                sunk++;
                pieceSunk[body] = Mathf.Max(pieceSunk.TryGetValue(body, out var d0) ? d0 : 0f, dist);
                if (dist > deepest) { deepest = dist; where = body.name + " in " + rc.name + " (" + rc.GetType().Name + (rc is MeshCollider mc ? (mc.convex ? " convex" : " concave") : "") + ") of " + rc.attachedRigidbody?.name; }
            }
        }
    }
}
sb.Append("pieces " + pieces.Count + ", robot colliders " + robot.Count + ", sunk pairs " + sunk + ", pieces sunk " + pieceSunk.Count + ", deepest " + deepest.ToString("F2") + "\" " + where + "\n");
foreach (var kv in pieceSunk.OrderByDescending(k => k.Value).Take(6)) sb.Append("  " + kv.Key.name + " " + kv.Value.ToString("F2") + "\" v " + kv.Key.linearVelocity.magnitude.ToString("F1") + " at " + kv.Key.position.ToString("F1") + "\n");
return sb.ToString();
