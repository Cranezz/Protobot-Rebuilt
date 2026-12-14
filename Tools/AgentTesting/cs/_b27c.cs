// (Play, simulating) interlocks found + chain loops' sprockets and their bodies + strings.
var sb = new System.Text.StringBuilder();
foreach (var i in Protobot.Motion.Sandbox.Interlocks) sb.Append("interlock " + i.a.name + i.a.transform.position.ToString("F1") + " / " + i.b.name + i.b.transform.position.ToString("F1") + " down " + i.down + " up " + i.up + "\n");
foreach (var c in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ChainLoop>(FindObjectsSortMode.None)) {
  var tok = Protobot.Motion.Dynamics.Token(c.gameObject, "chain");
  sb.Append("chain " + c.transform.position.ToString("F2") + " token " + tok + "\n");
}
foreach (var s in Protobot.Motion.ChainLoop.AllSprockets()) {
  var rb = Protobot.Motion.Sandbox.BodyOf(s.part);
  sb.Append("  sprocket " + s.part.name + " " + s.part.GetComponent<Protobot.SavedObject>()?.id + " at " + s.part.transform.position.ToString("F2") + " body " + (rb ? rb.name : "none") + "\n");
}
return sb.ToString();
