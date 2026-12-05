// Skins test (Temp/skin.txt): "apply ID_PREFIX SKIN all|AREA_INDEX" / "remove ID_PREFIX" / "tray AREA_NAME|none" (opens the
// properties panel's skin tray) / "state" (counts, used, the selected part's skins) / "refresh" (the locker from the server).
var line = System.IO.File.ReadAllText("Temp/skin.txt").Trim();
var w = line.Split(' ');
System.Func<string, GameObject> Find = prefix => { foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) if (s.gameObject.activeInHierarchy && s.id != null && s.id.StartsWith(prefix)) return s.gameObject; return null; };
if (w[0] == "refresh") { var t = Protobot.Online.Cosmetics.Refresh(); return "refreshing"; }
if (w[0] == "apply") {
    var part = Find(w[1]); if (part == null) return "no part";
    var item = Protobot.Online.Cosmetics.Find(w[2]); if (item == null) return "no skin";
    var n = part.GetComponent<Renderer>().sharedMaterials.Length;
    var areas = w[3] == "all" ? System.Linq.Enumerable.Range(0, n) : new[] { int.Parse(w[3]) };
    return "applied " + Protobot.Online.PartSkins.Apply(part, areas, item) + " " + Protobot.Motion.Dynamics.Token(part, "skins");
}
if (w[0] == "remove") { var part = Find(w[1]); Protobot.Online.PartSkins.Remove(part, System.Linq.Enumerable.Range(0, 20)); return "removed " + Protobot.Motion.Dynamics.Token(part, "skins"); }
if (w[0] == "tray") {
    var pp = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.PartProperties>();
    var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    typeof(Protobot.Interface.PartProperties).GetField("openArea", flags).SetValue(pp, w.Length > 1 && w[1] != "none" ? line.Substring(5) : null);
    typeof(Protobot.Interface.PartProperties).GetField("shownVersion", flags).SetValue(pp, -1L);
    return "tray " + line.Substring(5);
}
var sb = new System.Text.StringBuilder("gears " + Protobot.Online.Cosmetics.Gears + " counts ");
foreach (var kv in Protobot.Online.Cosmetics.Counts) sb.Append(kv.Key + "=" + kv.Value + "(used " + Protobot.Online.PartSkins.Used(kv.Key) + ") ");
return sb.ToString();
