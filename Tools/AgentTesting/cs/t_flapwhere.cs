var o = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
    if (s.id == null || !(s.id.StartsWith("FWHL") || s.id.Contains("FLEX") || s.id.StartsWith("ZIPT"))) continue;
    var r = s.GetComponentInChildren<Renderer>(); if (r == null) continue;
    o.Append(s.id + " x " + r.bounds.min.x.ToString("F2") + ".." + r.bounds.max.x.ToString("F2") + " y " + r.bounds.min.y.ToString("F2") + "\n");
}
return o.ToString();
