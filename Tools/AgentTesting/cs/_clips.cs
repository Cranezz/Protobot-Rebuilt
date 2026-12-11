// (Play) Lists every visible TMP text on the interface that is cut off (ellipsis or truncated) or spills out of its box,
// appended to Temp/clips.txt under the name in Temp/clipname.txt. Returns how many.
var name = System.IO.File.Exists("Temp/clipname.txt") ? System.IO.File.ReadAllText("Temp/clipname.txt").Trim() : "?";
Canvas.ForceUpdateCanvases();
var sb = new System.Text.StringBuilder();
int n = 0;
foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsSortMode.None)) {
    if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text) || t.color.a < 0.05f) continue;
    var canvas = t.canvas;
    if (canvas == null || !canvas.enabled) continue;
    var group = t.GetComponentInParent<CanvasGroup>();
    if (group != null && group.alpha < 0.05f) continue;
    // hidden by a mask whose rect doesn't touch it (scrolled out of view)
    var r = t.rectTransform.rect;
    if (r.width < 1f || r.height < 1f) continue;
    t.ForceMeshUpdate();
    var info = t.textInfo;
    bool truncated = t.isTextTruncated;
    bool ellipsis = false;
    for (int i = 0; i < info.characterCount; i++) if (info.characterInfo[i].character == '…') ellipsis = true;
    bool source = t.text.Contains("…") || t.text.Contains("...");
    bool cut = truncated || (ellipsis && !source);
    // spills: wrapped off, text wider than its box by more than 2 px
    bool spills = !t.enableAutoSizing && t.text.Length > 2 && !t.enableWordWrapping && t.overflowMode == TMPro.TextOverflowModes.Overflow && t.preferredWidth > r.width + 2f && r.width > 4f;
    if (!cut && !spills) continue;
    var path = t.name; var p = t.transform.parent;
    for (int k = 0; k < 4 && p != null; k++) { path = p.name + "/" + path; p = p.parent; }
    var shown = t.text.Replace("\n", " ");
    if (shown.Length > 70) shown = shown.Substring(0, 70);
    sb.AppendLine(name + "\t" + (cut ? "CUT" : "SPILL") + "\t" + Mathf.RoundToInt(r.width) + "w\t" + path + "\t" + shown);
    n++;
}
System.IO.File.AppendAllText("Temp/clips.txt", sb.ToString());
return name + ": " + n;
