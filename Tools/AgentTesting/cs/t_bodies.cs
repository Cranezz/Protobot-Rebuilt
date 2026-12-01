var sb = Protobot.Motion.Sandbox.Instance;
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var bodies = (System.Collections.IList)typeof(Protobot.Motion.Sandbox).GetField("bodies", bf).GetValue(sb);
var o = new System.Text.StringBuilder();
foreach (var b in bodies) {
    var T = b.GetType();
    var rb = (Rigidbody)T.GetField("rb").GetValue(b);
    var nodes = (System.Collections.Generic.List<GameObject>)T.GetField("nodes").GetValue(b);
    if (rb == null || rb.mass > 2f) { o.Append("BODY m " + (rb ? rb.mass.ToString("F3") : "-") + " nodes " + nodes.Count + "\n"); continue; }
    var ids = nodes.Select(n => n.GetComponent<Protobot.SavedObject>()?.id ?? n.name).GroupBy(x => x).Select(g => g.Key + (g.Count() > 1 ? " x" + g.Count() : ""));
    o.Append("body m " + rb.mass.ToString("F3") + ": " + string.Join(", ", ids) + "\n");
}
return o.ToString();
