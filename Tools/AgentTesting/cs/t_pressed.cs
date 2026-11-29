// (Play, simulating) what each stage body (uids 566 stage 1, 178 stage 2, 116 carriage) overlaps now: other robot
// bodies' colliders it penetrates (depth), with that collider's part.
var o = new System.Text.StringBuilder();
var sb = Protobot.Motion.Sandbox.Instance;
var all = sb.Root.GetComponentsInChildren<Collider>().Where(c => c.gameObject.layer == 16 && c.enabled).ToList();
foreach (var uid in new[] { 566, 178, 116 }) {
    var rb = Protobot.Motion.Sandbox.BodyOf(Protobot.Builds.Timeline.Find(uid));
    o.Append(uid + ":");
    foreach (var a in rb.GetComponentsInChildren<Collider>()) foreach (var b in all) {
        if (b.attachedRigidbody == rb || Physics.GetIgnoreCollision(a, b)) continue;
        if (!a.bounds.Intersects(b.bounds)) continue;
        Vector3 dir; float depth;
        if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out dir, out depth) && depth > 0.005f)
            o.Append(" [" + a.transform.parent.name + "/" + a.name + " x body " + b.attachedRigidbody.mass.ToString("0.00") + " depth " + depth.ToString("0.000") + " dir " + dir.ToString("F1") + "]");
    }
    o.Append("\n");
}
return o.ToString();
