var sb = new System.Text.StringBuilder();
var nl = System.Environment.NewLine;
foreach (var h in UnityEngine.Object.FindObjectsByType<Protobot.Motion.HingePart>(FindObjectsSortMode.None))
    sb.Append("hinge min " + h.Min.ToString("F1") + " max " + h.Max.ToString("F1") + " neighbours " + string.Join(",", Protobot.GroupManager.Neighbours(h.gameObject).Select(g => g.name)) + nl);
foreach (var c in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ClawMotion>(FindObjectsSortMode.None)) {
    sb.Append("claw enabled " + c.enabled + " holes on body " + c.GetComponentsInChildren<Protobot.HoleCollider>(true).Count(h => h.transform.parent == c.transform));
    foreach (var f in c.Fingers) sb.Append(" | finger " + f.name + " holes " + f.GetComponentsInChildren<Protobot.HoleCollider>(true).Length + " riders " + c.Riders(f).Count);
    sb.Append(nl);
}
foreach (var u in UnityEngine.Object.FindObjectsByType<Protobot.Motion.UniversalJoint>(FindObjectsSortMode.None))
    sb.Append("uj bend " + u.Bend.ToString("F1") + " cross " + u.Cross.ToString("F2") + nl);
return sb.ToString();
