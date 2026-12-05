// For the top stage's parts (y above 14.5): held partners, pins, and parts whose boxes come within 0.1".
System.Func<UnityEngine.GameObject, string> N = g => (g.GetComponent<Protobot.SavedObject>()?.id ?? g.name) + g.transform.position.ToString("F1");
var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None).Where(o => o.id != null && o.gameObject.activeInHierarchy).ToList();
System.Func<UnityEngine.GameObject, UnityEngine.Bounds> B = g => { var rs = g.GetComponentsInChildren<UnityEngine.MeshRenderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; };
var held = Protobot.CadImport.CadHold.HeldPairs().ToList();
var pins = Protobot.CadImport.CadHold.Pins().ToList();
var sb = new System.Text.StringBuilder();
foreach (var o in all.Where(o => (o.id == "CCHL-1x2-8" || o.id == "CCHL-1x2-30") && o.transform.position.y > 14.5f)) {
    var g = o.gameObject; var b = B(g); b.Expand(0.2f);
    sb.Append(N(g)).Append("\n  held: ").Append(string.Join(", ", held.Where(h => h.a == g || h.b == g).Select(h => N(h.a == g ? h.b : h.a))));
    sb.Append("\n  pins: ").Append(string.Join(", ", pins.Where(h => h.a == g || h.b == g).Select(h => N(h.a == g ? h.b : h.a) + " at " + h.point.ToString("F1"))));
    sb.Append("\n  near: ").Append(string.Join(", ", all.Where(x => x != o && B(x.gameObject).Intersects(b)).Select(x => N(x.gameObject)))).Append('\n');
}
return sb.ToString();
