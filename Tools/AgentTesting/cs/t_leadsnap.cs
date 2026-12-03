// (Play) Lead screw segments snapping end to end (Placement/LeadScrewSnap): a 12" shaft upright at (300, 20, 300), one
// kit lead screw segment on it, then two more placed by the snap (the first over the shaft above it, the next over the
// segment), a nut on the first; prints the spacing, turns and how far the nut can travel (all three: ~3.6").
var id = UnityEngine.PlayerPrefs.GetString("t_leadsnap_id", "MCMS-Screw Kit-Worm Gear");
var P = new Vector3(300f, 20f, 300f);
var up = Vector3.up;
foreach (var old in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None))
    if ((old.transform.position - P).magnitude < 10f) UnityEngine.Object.DestroyImmediate(old.gameObject);
var shaft = Protobot.EditorTools.MotionTestRig.Shaft(P, up, 12);
System.Func<GameObject, Protobot.HoleCollider> middle = p => {
    var c = p.GetComponent<MeshFilter>().sharedMesh.bounds.center;
    return p.GetComponentsInChildren<Protobot.HoleCollider>(true).Where(h => h.transform.parent == p.transform).OrderBy(h => (h.transform.localPosition - c).sqrMagnitude).First();
};
var a = Protobot.EditorTools.MotionTestRig.Make(id, P, Quaternion.identity);
var ha = middle(a);
a.transform.rotation = Quaternion.FromToRotation(ha.transform.forward, up) * a.transform.rotation;
a.transform.position += (P - up * 3f) - ha.transform.position;
Physics.SyncTransforms();
var sb = new System.Text.StringBuilder();
var parts = new System.Collections.Generic.List<GameObject> { a };
for (var n = 0; n < 2; n++) {
    var last = parts[parts.Count - 1];
    var b = Protobot.EditorTools.MotionTestRig.Make(id, P + Vector3.right * 5f, Quaternion.Euler(30f, 70f, 10f));
    Physics.SyncTransforms();
    var hover = n == 0 ? shaft : last;
    var point = middle(last).transform.position + up * (n == 0 ? 1.0f : 0.5f);
    if (n == 0) point += Vector3.right * 0.1f;
    Protobot.Transformations.Displacement d;
    var ok = Protobot.LeadScrewSnap.Snap(b, id, b, hover, point, b.transform.rotation, out d);
    if (!ok) { sb.AppendLine("snap " + n + " refused"); UnityEngine.Object.DestroyImmediate(b); break; }
    b.transform.SetPositionAndRotation(d.translation.Position, d.rotation.Orientation);
    Physics.SyncTransforms();
    parts.Add(b);
}
for (var i = 0; i < parts.Count; i++) {
    var h = middle(parts[i]).transform;
    var off = Vector3.ProjectOnPlane(h.position - P, up).magnitude;
    sb.AppendLine("segment " + i + ": along " + Vector3.Dot(h.position - P, up).ToString("0.000") + ", off the shaft " + off.ToString("0.000")
                  + ", turn vs first " + Quaternion.Angle(parts[i].transform.rotation, a.transform.rotation).ToString("0.0") + " deg");
}
var nut = Protobot.EditorTools.MotionTestRig.Make("MCMS-Screw Kit-Worm Nut", P, Quaternion.identity);
var ns = Protobot.Motion.GearKit.Measure(nut);
var rot = Quaternion.FromToRotation(ns.longAxis, up);
nut.transform.SetPositionAndRotation(middle(a).transform.position - rot * nut.GetComponent<MeshFilter>().sharedMesh.bounds.center, rot);
Physics.SyncTransforms();
var rotors = Protobot.Motion.GearTrain.Rotors();
var rotor = rotors.FirstOrDefault(r => r.parts.Contains(a));
if (rotor == null) return sb + "no rotor through the segments";
sb.AppendLine("rotor parts: " + rotor.parts.Count + " (segments in it: " + parts.Count(p => rotor.parts.Contains(p)) + ")");
var system = Protobot.Motion.GearTrain.SystemOf(rotor, rotors);
foreach (var s in Protobot.Motion.GearKit.Sliders(system))
    if (s.part == nut) sb.AppendLine("nut travels " + s.low.ToString("0.00") + " .. +" + s.high.ToString("0.00") + " (" + (s.high - s.low).ToString("0.00") + "\"), lead per radian " + s.inchesPerRadian.ToString("0.0000"));
return sb.ToString();
