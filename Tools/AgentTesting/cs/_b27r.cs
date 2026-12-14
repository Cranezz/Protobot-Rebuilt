// (tests) the tied stage's body's colliders off (Temp/b27n.txt "off") or on; which bodies its colliders touch (contact offset distance)
var cmd = System.IO.File.ReadAllText("Temp/b27n.txt").Trim();
var screw = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id != null && o.id.StartsWith("SCRW-3/4")).OrderBy(o => (o.transform.position - new Vector3(-9.38f, 6.27f, -30.91f)).magnitude).First();
var rb0 = Protobot.Motion.Sandbox.BodyOf(screw.gameObject); var rb = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => Mathf.Abs(r.mass - float.Parse(System.IO.File.ReadAllText("Temp/b27o.txt").Trim())) < 0.0006f).OrderBy(r => (r.worldCenterOfMass - rb0.worldCenterOfMass).magnitude).First();
var sb = new System.Text.StringBuilder();
if (cmd == "off" || cmd == "on") foreach (var c in rb.GetComponentsInChildren<Collider>()) c.enabled = cmd == "on";
var near = new Dictionary<string, int>();
foreach (var mine in rb.GetComponentsInChildren<Collider>()) {
  if (!mine.enabled) continue;
  foreach (var other in Physics.OverlapBox(mine.bounds.center, mine.bounds.extents + Vector3.one * 0.05f, Quaternion.identity, ~0)) {
    if (other.attachedRigidbody == null || other.attachedRigidbody == rb || Physics.GetIgnoreCollision(mine, other)) continue;
    if (!Physics.ComputePenetration(mine, mine.transform.position, mine.transform.rotation, other, other.transform.position, other.transform.rotation, out var dir, out var dist)) continue; var key = "d" + dist.ToString("F3") + " dir " + dir.ToString("F1") + " " + other.name + " " + other.attachedRigidbody.mass.ToString("F3") + " " + other.attachedRigidbody.worldCenterOfMass.ToString("F1");
    near[key] = near.TryGetValue(key, out var k) ? k + 1 : 1;
  }
}
foreach (var kv in near) sb.Append("near body " + kv.Key + " pairs " + kv.Value + "\n");
return "colliders " + rb.GetComponentsInChildren<Collider>().Count(c => c.enabled) + " layer " + rb.GetComponentsInChildren<Collider>().FirstOrDefault()?.gameObject.layer + "\n" + sb;
