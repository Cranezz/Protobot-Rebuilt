// (Play, Simulate running or just started) everything Simulate built, sorted: each body's mass, middle, inertia, colliders and
// joints. The same build must give the same text whichever version of the code made it.
var L = new List<string>(); var c = System.Globalization.CultureInfo.InvariantCulture;
System.Func<Vector3, string> V = v => v.x.ToString("F3", c) + "," + v.y.ToString("F3", c) + "," + v.z.ToString("F3", c);
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) {
    var cols = rb.GetComponentsInChildren<Collider>().Where(k => k.enabled && k.attachedRigidbody == rb).ToList();
    L.Add("BODY " + rb.name + " m " + rb.mass.ToString("F4", c) + " com " + V(rb.centerOfMass) + " in " + V(rb.inertiaTensor) + " kin " + rb.isKinematic + " cols " + cols.Count + " trig " + cols.Count(k => k.isTrigger) + " size " + V(cols.Aggregate(Vector3.zero, (s, k) => s + k.bounds.size)) + " friction " + cols.Sum(k => k.sharedMaterial != null ? k.sharedMaterial.dynamicFriction : 0f).ToString("F2", c));
    foreach (var j in rb.GetComponents<Joint>()) L.Add("JOINT " + j.GetType().Name + " " + rb.name + " > " + (j.connectedBody ? j.connectedBody.name : "world") + " a " + V(j.anchor) + " ax " + V(j.axis) + " ca " + V(j.connectedAnchor) + " ms " + j.massScale.ToString("F2", c) + "/" + j.connectedMassScale.ToString("F2", c));
}
L.Sort(System.StringComparer.Ordinal);
System.IO.File.WriteAllLines("Temp/simdump.txt", L); return L.Count + " lines, bodies " + L.Count(x => x[0] == 'B');
