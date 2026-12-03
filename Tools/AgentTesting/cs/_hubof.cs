// what goes through the middle hole of 48T #45 vs #101: screws/shafts whose line passes near the gear's middle hole
var sb = new System.Text.StringBuilder();
foreach (var uid in new[] { 45, 101, 2001234 }) {
    var g = Protobot.Builds.Timeline.Find(uid);
    var mesh = g.GetComponent<MeshFilter>().sharedMesh;
    var mid = g.transform.TransformPoint(mesh.bounds.center);
    var holes = g.GetComponentsInChildren<Protobot.HoleCollider>(true).Where(h => h.transform.parent == g.transform).OrderBy(h => (h.transform.position - mid).sqrMagnitude).ToList();
    var axle = holes.First();
    sb.Append("48T#" + uid + " middle hole " + axle.transform.position.ToString("F2") + " size " + axle.transform.lossyScale.ToString("F3") + " dir " + axle.transform.forward.ToString("F2") + " insert " + (g.GetComponentInChildren<Protobot.HoleInsert>(true) != null) + " neighbours " + string.Join(", ", Protobot.GroupManager.Neighbours(g).Where(x => x != null).Select(x => x.name.Replace("(Clone)", "") + "#" + x.GetComponent<Protobot.SavedObject>()?.uid)) + "\n");
    foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
        if (s.GetComponent<Protobot.Screw>() == null && !s.id.StartsWith("SHFT")) continue;
        var t = s.transform;
        var off = Vector3.ProjectOnPlane(axle.transform.position - t.position, t.forward).magnitude;
        if (off < 0.3f && Mathf.Abs(Vector3.Dot(t.forward, axle.transform.forward)) > 0.9f && (t.position - axle.transform.position).magnitude < 4f)
            sb.Append("   " + s.id + "#" + s.uid + " off-line " + off.ToString("0.000") + " joint " + Protobot.Motion.Linkage.IsJoint(s.gameObject) + " spinsOn " + Protobot.Motion.Linkage.SpinsOn(s.gameObject, g) + " neighbours " + string.Join(", ", Protobot.GroupManager.Neighbours(s.gameObject).Where(x => x != null).Select(x => x.name.Replace("(Clone)", "") + "#" + x.GetComponent<Protobot.SavedObject>()?.uid).Take(10)) + "\n");
    }
}
return sb.ToString();
