var sb = new System.Text.StringBuilder();
foreach (var p in Protobot.Motion.Sandbox.LooseParts) {
  if (p == null) continue;
  var so = p.GetComponent<Protobot.SavedObject>();
  Rigidbody rb = null;
  foreach (var src in p.GetComponentsInChildren<Renderer>()) { foreach (var c in Protobot.Motion.Sandbox.CopiesOf(src)) { rb = c.GetComponentInParent<Rigidbody>(); if (rb) break; } if (rb) break; }
  sb.Append(so.id + " at " + p.transform.position.ToString("F2") + " -> m" + (rb ? rb.mass.ToString("F3") : "?") + "\n");
}
sb.Append("ties: " + string.Join(" | ", Protobot.Motion.Sandbox.ChainTies.Select(t => (t.part ? t.part.name + " " + t.part.transform.position.ToString("F2") : "-"))));
return sb.ToString();
