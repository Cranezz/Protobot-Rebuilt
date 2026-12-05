var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None);
var screw = all.Where(s => s.id == "SCRW-1.00in").Select(s => s.gameObject).FirstOrDefault();
var gear = all.Where(s => s.id == "GEAR-High Strength-84T").Select(s => s.gameObject).First();
var sb = new System.Text.StringBuilder();
sb.Append("screw at " + screw.transform.position.ToString("F2") + " fwd " + screw.transform.forward.ToString("F2") + "\n");
var line = screw.transform.position;
foreach (var h in gear.GetComponentsInChildren<Protobot.HoleCollider>(true).OrderBy(h => Vector3.ProjectOnPlane(h.transform.position - line, Vector3.right).magnitude).Take(3))
    sb.Append("gear hole " + h.transform.position.ToString("F2") + " off-line " + Vector3.ProjectOnPlane(h.transform.position - line, Vector3.right).magnitude.ToString("F2") + "\n");
foreach (var arm in all.Where(s => s.id == "CCHL-1x2-25" && s.transform.position.x < 0))
    foreach (var h in arm.GetComponentsInChildren<Protobot.HoleCollider>(true).Where(h => Mathf.Abs(h.transform.forward.x) > 0.9f).OrderBy(h => Vector3.ProjectOnPlane(h.transform.position - line, Vector3.right).magnitude).Take(2))
        sb.Append("arm hole " + h.transform.position.ToString("F2") + " off-line " + Vector3.ProjectOnPlane(h.transform.position - line, Vector3.right).magnitude.ToString("F2") + "\n");
var det = screw.GetComponentInChildren<Protobot.HoleDetector>();
sb.Append("detector " + (det != null ? "holes " + det.GetType().GetField("holes", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public)?.GetValue(det) : "none"));
return sb.ToString();
