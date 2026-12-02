// (Play) Build 130's fixes. Temp/fix130.txt: "saw DEG" (a 20-hole C-channel cut at DEG from square: the tilt read
// back, the pieces' sizes), "bt" (opens the Build together window: what it built, then closes it), "snap" (the Global
// grid snap's math), "drag" (a Global axis drag through the real PositionTool path).
var cmd = System.IO.File.ReadAllText("Temp/fix130.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
var inv = System.Globalization.CultureInfo.InvariantCulture;
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
if (cmd[0] == "saw") {
  Protobot.PartsManager.DestroyLoadedObjects();
  var a = Protobot.PartsManager.GeneratePart("CCHL-1x2-20", Vector3.zero, Quaternion.identity);
  var saw = UnityEngine.Object.FindFirstObjectByType<Protobot.Tools.PartSaw>(FindObjectsInactive.Include);
  var T = typeof(Protobot.Tools.PartSaw);
  T.GetMethod("BeginCut", F).Invoke(saw, new object[] { a });
  T.GetMethod("SetTilt", F).Invoke(saw, new object[] { float.Parse(cmd[1], inv) });
  sb.AppendLine("tilt now " + ((float)T.GetProperty("Tilt", F).GetValue(saw)).ToString("F2", inv) + " normal " + ((Vector3)T.GetField("normal", F).GetValue(saw)).ToString("F3") + " part size " + a.GetComponent<Renderer>().bounds.size.ToString("F2"));
  T.GetMethod("ApplyCut", F).Invoke(saw, null);
  foreach (var p in Protobot.PartsManager.FindLoadedObjects()) { var r = p.GetComponent<Renderer>(); sb.AppendLine("  piece " + p.GetComponent<Protobot.SavedObject>().id + " size " + (r != null ? r.bounds.size.ToString("F2") : "?") + " mid " + (r != null ? r.bounds.center.ToString("F2") : "?")); }
  return sb.ToString();
}
if (cmd[0] == "bt") {
  var ui = typeof(Protobot.Interface.Interface).Assembly.GetType("Protobot.Interface.BuildTogetherUi");
  ui.GetMethod("Open", F).Invoke(null, null);
  var dialog = (Protobot.Interface.Dialog)ui.GetField("dialog", F).GetValue(null);
  if (dialog == null) return "no dialog";
  foreach (Transform c in dialog.Body) { var t = c.GetComponentInChildren<TMPro.TextMeshProUGUI>(); sb.Append(c.name + (t != null ? " '" + t.text.Substring(0, Mathf.Min(24, t.text.Length)) + "'" : "") + " h " + ((RectTransform)c).rect.height.ToString("F0") + " | "); }
  dialog.Close();
  return sb.ToString();
}
if (cmd[0] == "snap") {
  var G = typeof(Protobot.Tools.TransformGizmo);
  var old = Protobot.Tools.TransformGizmo.MoveStep;
  Protobot.Tools.TransformGizmo.MoveStep = 0.125f;
  System.Func<Vector3, Vector3, Vector3?, Vector3> S = (t, s, ax) => Protobot.Tools.TransformGizmo.SnapToGrid(t, s, ax);
  sb.AppendLine("x drag from 0.03 to 1.21 -> " + S(new Vector3(1.21f, 0.37f, 0.4f), new Vector3(0.03f, 0.37f, 0.4f), Vector3.right).ToString("F4"));
  sb.AppendLine("-x drag from 0.03 to -0.99 -> " + S(new Vector3(-0.99f, 0.37f, 0.4f), new Vector3(0.03f, 0.37f, 0.4f), Vector3.left).ToString("F4"));
  sb.AppendLine("plane xz from (0.03,0.37,0.4) to (0.71,0.37,1.33) -> " + S(new Vector3(0.71f, 0.37f, 1.33f), new Vector3(0.03f, 0.37f, 0.4f), null).ToString("F4"));
  sb.AppendLine("diagonal axis keeps steps -> " + S(new Vector3(1f, 1f, 0f), new Vector3(0.03f, 0f, 0f), new Vector3(1f, 1f, 0f).normalized).ToString("F4"));
  Protobot.Tools.TransformGizmo.MoveStep = old;
  return sb.ToString();
}
return "?";
