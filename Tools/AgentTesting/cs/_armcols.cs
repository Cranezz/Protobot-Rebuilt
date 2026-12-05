var root = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Simulation" && t.GetComponentInChildren<Rigidbody>() != null).Select(t => t.gameObject).First();
var s = "";
foreach (var c in root.GetComponentsInChildren<Collider>()) {
    if (c.attachedRigidbody == null) { s += "static " + c.name + " " + c.bounds.min.ToString("F2") + ".." + c.bounds.max.ToString("F2") + "\n"; continue; }
    if (c.bounds.min.y < 0.4f || c.bounds.size.magnitude > 6f) s += c.attachedRigidbody.name + "/" + c.name + " " + c.GetType().Name + " " + c.bounds.min.ToString("F2") + ".." + c.bounds.max.ToString("F2") + "\n";
}
foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.gameObject.layer == 17)) s += "ground " + c.name + " " + c.bounds.min.ToString("F2") + ".." + c.bounds.max.ToString("F2") + "\n";
return s;
