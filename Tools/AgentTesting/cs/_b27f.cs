// (Play) bug #27: the stages' heights relative to the chassis rail (dy from built), motor levels, ties drawable.
var sb = new System.Text.StringBuilder();
var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None);
var rail = all.First(o => o.id == "CCHL-1x2-30" && (o.transform.position - new Vector3(-11.7f, 4.9f, -24.2f)).magnitude < 0.3f);
System.Func<Protobot.SavedObject, float> Dy = o => Protobot.Motion.Sandbox.SimPoint(o.gameObject, o.transform.position).y - o.transform.position.y;
var baseDy = Dy(rail);
sb.Append("chassis dy " + baseDy.ToString("F2") + " | ");
foreach (var o in all) {
  if (o.id == null || !o.id.StartsWith("CCHL-1x2-")) continue;
  if (o.id == "CCHL-1x2-30" && o.transform.position.y < 8f) continue;
  if (o.id.EndsWith("-6") && Mathf.Abs(o.transform.position.x + 7.65f) > 0.2f) continue;
  sb.Append(o.id.Substring(9) + o.transform.position.ToString("F1") + " " + (Dy(o) - baseDy).ToString("F2") + "  ");
}
sb.Append("\n");
foreach (var m in Protobot.Motion.MotorDrive.All.Where(m => m != null && Mathf.Abs(m.transform.position.x + 10.2f) < 0.3f && m.transform.position.y > 7.5f)) sb.Append("level " + m.Level.ToString("F2") + " ");
foreach (var t in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ZipTie>(FindObjectsSortMode.None)) sb.Append(" zip " + (t.Shape != null && t.Shape.Valid));
return sb.ToString();
