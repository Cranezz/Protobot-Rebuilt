// (Play) bug #27: lists the build's zip ties, chains and strings with what their posts are on.
var sb = new System.Text.StringBuilder();
foreach (var t in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ZipTie>(FindObjectsSortMode.None)) {
  var sp = t.GetComponent<Protobot.SavedObject>();
  sb.Append("tie " + t.name + " id " + (sp ? sp.id : "?") + " at " + t.transform.position + " active " + t.gameObject.activeInHierarchy + "\n");
  foreach (var p in t.posts) sb.Append("   post " + (p.part ? p.part.name + " [" + p.part.GetComponent<Protobot.SavedObject>()?.id + "]" : "none") + " what " + p.what + " r " + p.radius + " hole " + p.hole + " c " + p.Center + "\n");
  var rs = t.GetComponentsInChildren<Renderer>(true); sb.Append("   renderers " + rs.Length + " enabled " + System.Linq.Enumerable.Count(rs, r => r.enabled) + "\n");
}
foreach (var c in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ChainLoop>(FindObjectsSortMode.None)) sb.Append("chain " + c.name + " " + c.GetComponent<Protobot.SavedObject>()?.id + " at " + c.transform.position + "\n");
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.Motion.StringLine>(FindObjectsSortMode.None)) sb.Append("string " + s.name + " " + s.GetComponent<Protobot.SavedObject>()?.id + "\n");
sb.Append("sandbox " + Protobot.Motion.Sandbox.Running);
return sb.ToString();
