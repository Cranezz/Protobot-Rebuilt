var sb = new System.Text.StringBuilder();
foreach (var t in Protobot.PartsManager.partTypes) {
  if (t == null || t.id == null) continue;
  if (!new[] { "MCMS", "CLMP", "BRNG", "BLCK", "LKBR", "FWHL", "OMNI", "TWHL", "MECN", "SHFT", "GEAR", "SPKT", "RAIL", "LMTK", "PLTE", "RBMP", "PNMT", "SNDF" }.Contains(t.id)) continue;
  var g = t.GetComponent<Protobot.PartGenerator>();
  if (g == null) { sb.AppendLine(t.id + " no gen"); continue; }
  sb.Append(t.id + ": ");
  var old = g.param1 != null ? g.param1.value : null;
  var opts = g.GetParam1Options(); if (opts == null) { sb.AppendLine("null opts"); continue; }
  foreach (var o in opts) {
    sb.Append(o);
    if (g.UsesTwoParams && g.param2 != null) { g.param1.value = o; try { var l = g.GetParam2Options(); sb.Append(" [" + (l == null ? "custom" : string.Join(",", l.Take(12))) + "]"); } catch (System.Exception e) { sb.Append(" [?]"); } }
    sb.Append(" | ");
  }
  if (old != null) g.param1.value = old;
  sb.AppendLine();
}
sb.AppendLine("bands: " + string.Join(", ", Protobot.Motion.ElasticKind.All.Select(k => k.key)));
return sb.ToString();
