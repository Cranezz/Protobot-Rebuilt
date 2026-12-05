// (Play) a battery clip and a battery at the origin far away: their boxes, holes and meshes
var clip = Protobot.EditorTools.MotionTestRig.Make("BTCL", new Vector3(40f, 0f, 0f), Quaternion.identity);
var batt = Protobot.EditorTools.MotionTestRig.Make("BTRY", new Vector3(50f, 0f, 0f), Quaternion.identity);
var s = "";
foreach (var p in new[] { clip, batt }) {
    var mf = p.GetComponent<MeshFilter>();
    s += p.GetComponent<Protobot.SavedObject>().id + " mesh " + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.name + " bounds " + mf.sharedMesh.bounds.center.ToString("F2") + " size " + mf.sharedMesh.bounds.size.ToString("F2") + " scale " + p.transform.lossyScale.ToString("F2") : "none") + " children " + string.Join(",", p.transform.Cast<Transform>().Select(t => t.name)) + "\n";
    foreach (var h in p.GetComponentsInChildren<Protobot.HoleCollider>(true)) s += "  hole " + p.transform.InverseTransformPoint(h.transform.position).ToString("F2") + " fwd " + p.transform.InverseTransformDirection(h.transform.forward).ToString("F1") + " size " + h.holeData.size.ToString("F2") + "\n";
}
s += "clip part data: " + string.Join(",", clip.GetComponents<Component>().Select(c => c.GetType().Name));
return s;
