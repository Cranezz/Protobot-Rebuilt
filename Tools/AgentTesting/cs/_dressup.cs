// Puts skins and charms on the open robot for pictures: skins on the biggest parts, three charms.
var parts = new System.Collections.Generic.List<Protobot.SavedObject>();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) if (s.gameObject.activeInHierarchy && s.GetComponent<UnityEngine.Renderer>() != null) parts.Add(s);
parts.Sort((a, b) => b.GetComponent<UnityEngine.Renderer>().bounds.size.sqrMagnitude.CompareTo(a.GetComponent<UnityEngine.Renderer>().bounds.size.sqrMagnitude));
var skins = new[] { "finish.galaxy", "finish.lava", "finish.carbon", "finish.ocean", "finish.stripes", "color.orange", "color.white" };
var log = "";
int k = 0;
foreach (var p in parts) {
    if (k >= skins.Length) break;
    var id = p.id ?? "";
    if (!(id.StartsWith("CCHL") || id.StartsWith("CHNL") || id.StartsWith("PLTE") || id.StartsWith("VX") || id.StartsWith("ANGL"))) continue;
    var n = p.GetComponent<UnityEngine.Renderer>().sharedMaterials.Length;
    var slots = new System.Collections.Generic.List<int>(); for (int i = 0; i < n; i++) slots.Add(i);
    var ok = Protobot.Online.PartSkins.Apply(p.gameObject, slots, Protobot.Online.Cosmetics.Find(skins[k]));
    log += id + "=" + skins[k] + ":" + ok + " ";
    k++;
}
var charms = new[] { "charm.duck", "charm.trophy", "charm.crystal" };
int c = 0;
foreach (var p in parts) {
    if (c >= charms.Length) break;
    if (!(p.id ?? "").StartsWith("CCHL")) continue;
    var b = p.GetComponent<UnityEngine.Renderer>().bounds;
    var top = new UnityEngine.Vector3(b.center.x + (c - 1) * 2f, b.max.y, b.max.z + 0.05f);
    Protobot.Online.PartCharms.Hang(p.gameObject, Protobot.Online.Cosmetics.Find(charms[c]), p.transform.InverseTransformPoint(top));
    log += "charm " + charms[c] + " on " + p.id + " ";
    c++;
}
return log;
