// (Play, simulating) colliders near the tied stage's body that touch it (ComputePenetration), and their bodies.
var screw = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id != null && o.id.StartsWith("SCRW-3/4")).OrderBy(o => (o.transform.position - new Vector3(-9.38f, 6.27f, -30.91f)).magnitude).First();
var rb = Protobot.Motion.Sandbox.BodyOf(screw.gameObject);
var sb = new System.Text.StringBuilder("body children " + rb.transform.childCount + " colliders " + rb.GetComponentsInChildren<Collider>().Length + "\n");

foreach (var mine in rb.GetComponentsInChildren<Collider>()) {
  foreach (var other in Physics.OverlapBox(mine.bounds.center, mine.bounds.extents + Vector3.one * 0.05f, Quaternion.identity, ~0)) {
    if (other.attachedRigidbody == null || other.attachedRigidbody == rb || Physics.GetIgnoreCollision(mine, other) || !Physics.GetIgnoreLayerCollision(mine.gameObject.layer, other.gameObject.layer) == false && false) continue; if (Physics.GetIgnoreLayerCollision(mine.gameObject.layer, other.gameObject.layer)) continue;
    if (Physics.ComputePenetration(mine, mine.transform.position, mine.transform.rotation, other, other.transform.position, other.transform.rotation, out var dir, out var dist))
      sb.Append(mine.name + " vs " + other.name + " (" + (other.attachedRigidbody ? other.attachedRigidbody.mass.ToString("F3") : "static") + ") dir " + dir.ToString("F2") + " d " + dist.ToString("F3") + "\n");
  }
}
return sb.ToString();
