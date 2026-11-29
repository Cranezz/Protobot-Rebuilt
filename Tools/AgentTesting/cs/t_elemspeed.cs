// (Play, simulating) every loose game element in the build: speed, spin, height, and what robot body it touches.
var o = new System.Text.StringBuilder("t " + Time.time.ToString("0.0") + "\n");
foreach (var p in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
    if (p.id == null || !Protobot.StackPlaceDisplacement.Stacks(p.id)) continue;
    var rb = Protobot.Motion.Sandbox.BodyOf(p.gameObject);
    if (rb == null) continue;
    var touching = new System.Collections.Generic.HashSet<string>();
    foreach (var c in rb.GetComponentsInChildren<Collider>()) foreach (var other in Physics.OverlapBox(c.bounds.center, c.bounds.extents + Vector3.one * 0.03f, Quaternion.identity, 1 << 16))
        if (other.attachedRigidbody != null && other.attachedRigidbody != rb) touching.Add(other.attachedRigidbody.mass.ToString("0.00"));
    o.Append(p.id + " v " + rb.linearVelocity.magnitude.ToString("0.0") + " w " + (rb.angularVelocity.magnitude * Mathf.Rad2Deg).ToString("0") + " y " + rb.worldCenterOfMass.y.ToString("0.0") + " touching " + string.Join(",", touching) + "\n");
}
return o.ToString();
