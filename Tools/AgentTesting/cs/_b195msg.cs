// (Play) the feedback line, the mechanism check's cards and opens the collision window.
var sb = new System.Text.StringBuilder();
foreach (var f in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None)) if (f.text.Contains("Nothing holds")) sb.Append("on screen: " + f.text + "\n");
foreach (var r in Protobot.Motion.MechanismCheck.All()) sb.Append(r.title + " " + r.verdict + ": " + r.summary + "\n");
return sb.ToString();
