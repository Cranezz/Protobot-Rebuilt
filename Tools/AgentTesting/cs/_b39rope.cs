// (Play) issue #39: each string's nodes (post part, place, which sim body holds it), the cascade couplings, the slides.
var sb = new System.Text.StringBuilder();
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public;
var sim = Protobot.Motion.Sandbox.Instance;
System.Collections.IDictionary bodyOf = sim != null ? (System.Collections.IDictionary)typeof(Protobot.Motion.Sandbox).GetField("bodyOf", bf).GetValue(sim) : null;
System.Func<GameObject, string> B = g => { if (bodyOf == null || g == null || !bodyOf.Contains(g)) return "none"; var rb = (Rigidbody)bodyOf[g].GetType().GetField("rb").GetValue(bodyOf[g]); return rb == null ? "nobody" : "m" + rb.mass.ToString("F3") + "#" + rb.GetInstanceID(); };
foreach (var line in Protobot.Motion.StringLine.All) {
    if (line == null) continue;
    sb.Append(line.name + " kind " + line.kind.name + " chain " + line.kind.IsChain + " nodes " + line.nodes.Count + " len " + line.length.ToString("F2") + "\n");
    foreach (var n in line.nodes) {
        var p = n.post;
        sb.Append("   " + (p?.part != null ? p.part.name + " " + (p.part.GetComponent<Protobot.SavedObject>()?.id) : "-") + " at " + (p != null ? p.Center.ToString("F2") : "-") + " r " + (p != null ? p.radius.ToString("F3") : "-") + " spool " + n.spool + " body " + B(p?.part) + "\n");
    }
}
sb.Append(Protobot.Motion.Sandbox.CascadeRopesText());
return sb.ToString();
