Physics.SyncTransforms();
var sb = new System.Text.StringBuilder();
foreach (var x in new[] { -1.0f, 1.0f }) {
    var point = new Vector3(x, 2.75f + 0.3f, -3.9f); var into = Vector3.forward;
    foreach (var hit in Physics.RaycastAll(point - into * 1f, into, 2f, 1 << Protobot.HoleCollider.HOLE_COLLISIONS_LAYER, QueryTriggerInteraction.Collide).OrderBy(h => h.distance)) {
        var hole = hit.collider.GetComponent<Protobot.HoleCollider>();
        if (hole == null) continue;
        var off = hole.transform.position - point;
        sb.Append("x " + x + ": " + hole.GetComponentInParent<Protobot.SavedObject>().id + " hole " + hole.transform.position.ToString("F2") + " fwd " + hole.transform.forward.ToString("F2") + " sideways " + Vector3.ProjectOnPlane(off, into).magnitude.ToString("F2") + " scale " + hole.transform.lossyScale.ToString("F2") + "\n");
    }
}
return sb.ToString();
