var sb = new System.Text.StringBuilder();
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16)) {
    if (!rb.GetComponentsInChildren<Renderer>().Any(r => r.name.Contains("Claw"))) continue;
    sb.Append("body m " + rb.mass.ToString("F2") + " colliders:\n");
    foreach (var c in rb.GetComponentsInChildren<Collider>()) sb.Append("  " + c.name + " " + c.GetType().Name + (c is MeshCollider mc ? (mc.convex ? " convex" : " concave") + " tris " + (mc.sharedMesh != null ? mc.sharedMesh.triangles.Length / 3 : 0) : "") + " bounds " + c.bounds.center.ToString("F1") + " size " + c.bounds.size.ToString("F1") + "\n");
}
return sb.Length == 0 ? "no claw body" : sb.ToString();
