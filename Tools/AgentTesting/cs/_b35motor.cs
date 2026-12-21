// (Play, #35's build) the tower motors' screws: what each is joined to, and the holes round it with their offsets.
var sb = new System.Text.StringBuilder();
foreach (var m in Protobot.Motion.MotorDrive.All) {
    if (m == null || m.transform.position.y < 2f) continue;
    sb.Append("MOTOR " + m.transform.position.ToString("F3") + " turn " + m.transform.eulerAngles.ToString("F2") + "\n");
    foreach (var h in m.GetComponentsInChildren<Protobot.HoleCollider>()) sb.Append("   hole " + h.transform.position.ToString("F3") + " fwd " + h.transform.forward.ToString("F3") + " size " + h.transform.lossyScale.ToString("F2") + " " + h.name + " holds " + h.detectors.Count + "\n");
    foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.Screw>(FindObjectsSortMode.None)) {
        if ((s.transform.position - m.transform.position).magnitude > 3.2f) continue;
        if (!s.gameObject.GetComponent<Protobot.SavedObject>().id.Contains("3/8in")) continue;
        sb.Append("  screw " + s.transform.position.ToString("F3") + " fwd " + s.transform.forward.ToString("F3") + " joined: " + string.Join(", ", Protobot.GroupManager.Neighbours(s.gameObject).Where(n => n != null).Select(n => n.GetComponent<Protobot.SavedObject>().id)) + "\n");
        foreach (var h in UnityEngine.Object.FindObjectsByType<Protobot.HoleCollider>(FindObjectsSortMode.None)) {
            var d = h.transform.position - s.transform.position; if (d.magnitude > 0.8f || Mathf.Abs(h.transform.forward.z) < 0.95f || new Vector2(d.x, d.y).magnitude > 0.2f) continue;
            sb.Append("      " + h.GetComponentInParent<Protobot.SavedObject>().id + " hole " + h.transform.position.ToString("F3") + " off " + new Vector2(d.x, d.y).ToString("F3") + " fwd " + h.transform.forward.ToString("F3") + " size " + h.transform.lossyScale.ToString("F2") + "\n");
        }
    }
}
return sb.ToString();
