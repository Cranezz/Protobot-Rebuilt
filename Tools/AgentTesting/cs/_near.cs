var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (s.id == null || s.id.StartsWith("SCRW") || s.id.StartsWith("NUT") || s.id.StartsWith("CCHL") || s.id.StartsWith("BRNG")) continue;
    var t = s.transform;
    sb.Append(s.id + " " + t.position.ToString("F2") + " fwd " + t.forward.ToString("F2") + (s.GetComponent<Protobot.Shaft>() != null ? " len " + s.GetComponent<Protobot.Shaft>().ShaftLength.ToString("F2") : "") + " || ");
}
return sb.ToString();
