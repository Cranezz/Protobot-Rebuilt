// (sandbox) robot colliders overlapping each omni wheel's colliders that aren't ignored, with depth.
var sb = Protobot.Motion.Sandbox.Instance;
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var omnis = (System.Collections.IEnumerable)typeof(Protobot.Motion.Sandbox).GetField("omnis", bf).GetValue(sb);
var all = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.gameObject.layer == 16 && c.enabled).ToList();
var o = new System.Text.StringBuilder();
foreach (var w in omnis) {
    var rb = (Rigidbody)w.GetType().GetField("rb").GetValue(w);
    if (rb == null) continue;
    o.Append("wheel at " + rb.position.ToString("F2") + " v " + rb.linearVelocity.ToString("F2") + "\n");
    foreach (var wc in rb.GetComponentsInChildren<Collider>()) {
        foreach (var c in all) {
            if (c.attachedRigidbody == rb || Physics.GetIgnoreCollision(wc, c)) continue;
            if (Physics.ComputePenetration(wc, wc.transform.position, wc.transform.rotation, c, c.transform.position, c.transform.rotation, out var dir, out var dist))
                o.Append("   touches " + c.name + " on " + (c.attachedRigidbody != null ? c.attachedRigidbody.name + " m" + c.attachedRigidbody.mass.ToString("F3") : "static") + " depth " + dist.ToString("F3") + "\n");
        }
    }
}
return o.ToString();
