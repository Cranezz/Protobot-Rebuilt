// (Play) hole colliders whose axis passes within 0.3" of Temp/b35near.txt's x y (axis along z): part, middle, offset.
var c = System.IO.File.ReadAllText("Temp/b35near.txt").Trim().Split(' ').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
var sb = new System.Text.StringBuilder();
foreach (var h in UnityEngine.Object.FindObjectsByType<Protobot.HoleCollider>(FindObjectsSortMode.None)) {
    var t = h.transform; if (Mathf.Abs(t.forward.z) < 0.98f) continue;
    var d = new Vector2(t.position.x - c[0], t.position.y - c[1]); if (d.magnitude > c[3]) continue;
    var p = t.GetComponentInParent<Protobot.SavedObject>();
    sb.Append((p ? p.id : "?") + " " + t.position.ToString("F3") + " off " + d.ToString("F3") + " size " + t.lossyScale.ToString("F2") + " holds " + (h.detectors != null ? h.detectors.Count : -1) + "\n");
}
return sb.ToString();
