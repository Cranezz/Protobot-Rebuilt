// (Play) The open import window's texts (every TMP text under it, in order) and a screenshot Temp/cadwin.png.
var sb = new System.Text.StringBuilder();
foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(UnityEngine.FindObjectsSortMode.None))
    if (t.isActiveAndEnabled && (t.name == "Title" || t.name == "Text" || t.name == "Summary") && t.text.Length > 0) sb.AppendLine(t.name + ": " + t.text.Replace("\n", " / "));
UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/cadwin.png"));
return sb.ToString();
