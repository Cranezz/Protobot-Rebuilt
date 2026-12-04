// (Simulating) the robot's lowest colliders: their body, name and bottom.
var cols = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.gameObject.layer == 16 && c.enabled).ToList();
return string.Join(" | ", cols.OrderBy(c => c.bounds.min.y).Take(8).Select(c => c.name + " (" + (c.attachedRigidbody != null ? c.attachedRigidbody.mass.ToString("0.00") : "-") + ") bottom " + c.bounds.min.y.ToString("F2") + " z " + c.bounds.center.z.ToString("F1")));
