// Play: the imported robot's parts (z < 0 side only, with "all" in Temp/cadpins.txt both), CAD pins and held pairs.
var sb = new System.Text.StringBuilder();
System.Func<UnityEngine.GameObject, string> N = g => { var s = g.GetComponent<Protobot.SavedObject>(); var r = g.GetComponentInChildren<UnityEngine.Renderer>(); return (s != null ? s.id : g.name) + "#" + (g.GetInstanceID() % 10000) + " c" + (r != null ? r.bounds.center.ToString("F1") : "") + " s" + (r != null ? r.bounds.size.ToString("F1") : ""); };
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
  if (o.transform.position.z < 0) sb.AppendLine("part " + N(o.gameObject));
foreach (var p in Protobot.CadImport.CadHold.Pins()) if (p.point.z < 0) sb.AppendLine("pin " + N(p.a) + " -- " + N(p.b) + " at " + p.point.ToString("F2") + " axis " + p.axis.ToString("F2"));
foreach (var h in Protobot.CadImport.CadHold.HeldPairs()) if (h.a.transform.position.z < 0 || h.b.transform.position.z < 0) sb.AppendLine("held " + N(h.a) + " -- " + N(h.b));
return sb.ToString();
