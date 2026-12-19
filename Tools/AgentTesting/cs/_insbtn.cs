// Finds the part panel's Insert button, presses it, lists the popup's items; Temp/insbtn.txt "pick N" picks item N.
var arg = System.IO.File.Exists("Temp/insbtn.txt") ? System.IO.File.ReadAllText("Temp/insbtn.txt").Trim() : "";
var sb = new System.Text.StringBuilder();
if (arg.StartsWith("pick")) {
  var popup = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.Popup>();
  if (popup == null) return "no popup";
  var buttons = popup.GetComponentsInChildren<UnityEngine.UI.Button>();
  int k = int.Parse(arg.Split(' ')[1]);
  foreach (var b in buttons) { var t = b.GetComponentInChildren<TMPro.TMP_Text>(); if (t != null && t.text.Trim().Length > 0) { if (k-- == 0) { b.onClick.Invoke(); return "picked " + t.text; } } }
  return "not found";
}
foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None)) {
  if (!t.gameObject.activeInHierarchy || !t.text.StartsWith("Insert")) continue;
  sb.AppendLine("label: " + t.text);
  var b = t.GetComponentInParent<UnityEngine.UI.Button>();
  if (b != null) { b.onClick.Invoke(); sb.AppendLine("pressed"); }
}
var pop = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.Popup>();
if (pop != null) foreach (var t in pop.GetComponentsInChildren<TMPro.TMP_Text>()) sb.AppendLine("  item: " + t.text);
return sb.ToString();
