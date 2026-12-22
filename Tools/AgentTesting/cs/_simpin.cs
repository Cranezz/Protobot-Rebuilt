// (Play, simulating on a field) Temp/simpin.txt: "put" stands a loose pin between the claw's open fingers / "where".
var cmd = System.IO.File.ReadAllText("Temp/simpin.txt").Trim();
var claw = UnityEngine.Object.FindFirstObjectByType<Protobot.Motion.ClawMotion>();
var at = Protobot.Motion.Sandbox.SimPoint(claw.gameObject, claw.transform.TransformPoint(new Vector3(0f, 0f, -2.6f)));
var floor = Protobot.Motion.Sandbox.FloorHeight ?? 0f;
var pin = UnityEngine.Object.FindObjectsByType<Protobot.Game.Pin>(FindObjectsSortMode.None).OrderBy(x => x.GetInstanceID()).First();
var rb = pin.GetComponentInParent<Rigidbody>();
if (cmd == "put") {
    rb.linearVelocity = rb.angularVelocity = Vector3.zero;
    foreach (var q in new[] { Quaternion.identity, Quaternion.Euler(90, 0, 0), Quaternion.Euler(0, 0, 90) }) {
        rb.transform.rotation = q; Physics.SyncTransforms();
        var bb = rb.GetComponentsInChildren<Collider>()[0].bounds; foreach (var c in rb.GetComponentsInChildren<Collider>()) bb.Encapsulate(c.bounds);
        if (bb.size.y > 5.5f) { rb.transform.position += new Vector3(at.x - bb.center.x, floor + bb.extents.y + 0.02f - bb.center.y, at.z - bb.center.z); break; }
    }
    rb.position = rb.transform.position; rb.rotation = rb.transform.rotation; rb.WakeUp();
}
var b = rb.GetComponentsInChildren<Collider>()[0].bounds; foreach (var c in rb.GetComponentsInChildren<Collider>()) b.Encapsulate(c.bounds);
return "pin " + b.center.ToString("0.0") + " size " + b.size.ToString("0.0") + " grab point " + at.ToString("0.0");
