var arm = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16 && Mathf.Abs(r.mass - 0.077f) < 0.002f).First();
var all = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.enabled && c.attachedRigidbody != arm).ToList();
var o = "arm colliders: " + arm.GetComponentsInChildren<Collider>().Length + "\n";
var b = new Bounds(arm.worldCenterOfMass, Vector3.zero);
foreach (var ac in arm.GetComponentsInChildren<Collider>()) {
    b.Encapsulate(ac.bounds);
    foreach (var c in all) {
        if (Physics.GetIgnoreCollision(ac, c) || !Physics.GetIgnoreLayerCollision(ac.gameObject.layer, c.gameObject.layer) == false) continue;
        if (Physics.ComputePenetration(ac, ac.transform.position, ac.transform.rotation, c, c.transform.position, c.transform.rotation, out var d, out var dist))
            o += "  " + ac.name + " into " + c.name + " (layer " + c.gameObject.layer + ", body " + (c.attachedRigidbody ? c.attachedRigidbody.mass.ToString("F3") : "static") + ") depth " + dist.ToString("F3") + "\n";
    }
}
return o + "arm bounds " + b.min.ToString("F2") + " .. " + b.max.ToString("F2");
