var boxes = UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b => b.gameObject.layer == 16).ToList();
var all = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.enabled).ToList();
var o = "";
foreach (var bx in boxes) {
    o += "box on m " + bx.attachedRigidbody.mass.ToString("F3") + " world size " + Vector3.Scale(bx.size, bx.transform.lossyScale).ToString("F2") + " bottom " + bx.bounds.min.y.ToString("F2") + "\n";
    foreach (var c in all) {
        if (c == bx || c.attachedRigidbody == bx.attachedRigidbody || Physics.GetIgnoreCollision(bx, c) || Physics.GetIgnoreLayerCollision(bx.gameObject.layer, c.gameObject.layer)) continue;
        if (Physics.ComputePenetration(bx, bx.transform.position, bx.transform.rotation, c, c.transform.position, c.transform.rotation, out var d, out var dist))
            o += "   into " + c.name + " layer " + c.gameObject.layer + " body " + (c.attachedRigidbody ? c.attachedRigidbody.mass.ToString("F3") : "static") + " depth " + dist.ToString("F3") + "\n";
    }
}
return o;
