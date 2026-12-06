// (Play, game running) For each piece sunk > 0.05" into the robot: which robot part (Sandbox.SourceOf), its depth and
// direction, the piece's speed, and what else touches it (layers 17 ground, 18 pieces, 19 field).
var pieces = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 18).ToList();
var sb = new System.Text.StringBuilder();
foreach (var body in pieces) {
    float worst = 0; string what = ""; Vector3 wdir = Vector3.zero;
    var others = new System.Collections.Generic.HashSet<string>();
    foreach (var pc in body.GetComponentsInChildren<Collider>()) {
        if (!pc.enabled || pc.isTrigger) continue;
        foreach (var rc in Physics.OverlapBox(pc.bounds.center, pc.bounds.extents + Vector3.one * 0.05f, Quaternion.identity, (1 << 16) | (1 << 17) | (1 << 18) | (1 << 19))) {
            if (rc.isTrigger || rc.attachedRigidbody == body) continue;
            if (!Physics.ComputePenetration(pc, pc.transform.position, pc.transform.rotation, rc, rc.transform.position, rc.transform.rotation, out var dir, out var dist)) continue;
            if (rc.gameObject.layer == 16) { if (dist > worst) { worst = dist; wdir = dir; var src = Protobot.Motion.Sandbox.SourceOf(rc.GetComponentInParent<Renderer>()); what = rc.name + " / " + rc.transform.parent?.name + " body " + rc.attachedRigidbody?.name + " m " + rc.attachedRigidbody?.mass.ToString("F2"); } }
            else others.Add(LayerMask.LayerToName(rc.gameObject.layer) + ":" + rc.name + (dist > 0.02f ? "(" + dist.ToString("F2") + ")" : ""));
        }
    }
    if (worst > 0.05f) sb.AppendLine(body.name + " sunk " + worst.ToString("F2") + " dir " + wdir.ToString("F2") + " in " + what + " | v " + body.linearVelocity.magnitude.ToString("F1") + " | touching " + string.Join(", ", others.Take(6)));
}
return sb.Length == 0 ? "none" : sb.ToString();
