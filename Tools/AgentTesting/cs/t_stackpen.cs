// (Play, not simulating, a t_stack tower built) starts the sandbox and at once, before it steps, measures how deep each
// tower piece's collision shapes overlap the next piece's and whether that pair collides; then stops.
if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle();
var tower = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)
    .Where(p => p.id != null && Protobot.StackPlaceDisplacement.Stacks(p.id) && Mathf.Abs(p.transform.position.x - 60) < 3 && Mathf.Abs(p.transform.position.z - 60) < 3)
    .OrderBy(p => p.transform.position.y).Take(4).ToList();
var o = new System.Text.StringBuilder();
for (var i = 0; i + 1 < tower.Count; i++) {
    var a = Protobot.Motion.Sandbox.BodyOf(tower[i].gameObject); var b = Protobot.Motion.Sandbox.BodyOf(tower[i + 1].gameObject);
    var ca = a.GetComponentsInChildren<Collider>(); var cb = b.GetComponentsInChildren<Collider>();
    float deepest = 0f; int pairs = 0, ignored = 0, touching = 0;
    foreach (var x in ca) foreach (var y in cb) {
        if (!x.bounds.Intersects(y.bounds)) continue;
        pairs++;
        if (Physics.GetIgnoreCollision(x, y)) ignored++;
        Vector3 d; float dep;
        if (Physics.ComputePenetration(x, x.transform.position, x.transform.rotation, y, y.transform.position, y.transform.rotation, out d, out dep)) { touching++; deepest = Mathf.Max(deepest, dep); }
    }
    o.Append(tower[i].id + " (" + ca.Length + " shapes, layer " + ca[0].gameObject.layer + ") / " + tower[i + 1].id + " (" + cb.Length + "): box pairs " + pairs + " overlapping " + touching + " deepest " + deepest.ToString("0.000") + " ignored " + ignored + "\n");
}
Protobot.Motion.Sandbox.Toggle();
return o.ToString();
