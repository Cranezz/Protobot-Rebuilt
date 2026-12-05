// (Play) Open File > Import robot from CAD…'s chooser, list its texts, screenshot Temp/cadsrc.png.
Protobot.CadImport.CadSources.Open();
var sb = new System.Text.StringBuilder();
foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(UnityEngine.FindObjectsSortMode.None))
    if (t.isActiveAndEnabled && t.text.Contains("coming soon")) sb.AppendLine(t.text.Replace("\n", " / "));
UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/cadsrc.png"));
return sb.ToString();
