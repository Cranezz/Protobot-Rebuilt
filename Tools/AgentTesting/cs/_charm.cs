// Build 150 charms (Temp/charm.txt): "own ID ID.." (adds to the in-memory owned list, for testing; the server's list
// comes back on the next refresh) / "hang PREFIX ID" (on the first part whose id starts PREFIX, at its top middle) /
// "state" / "off PREFIX" (takes the first one off) / "undo".
var line = System.IO.File.ReadAllText("Temp/charm.txt").Trim();
var w = line.Split(' ');
System.Func<string, UnityEngine.GameObject> Part = prefix => {
    foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
        if (s.gameObject.activeInHierarchy && (s.id ?? "").StartsWith(prefix)) return s.gameObject;
    return null;
};
if (w[0] == "own") { foreach (var id in System.Linq.Enumerable.Skip(w, 1)) Protobot.Online.Cosmetics.Owned.Add(id); return "owned " + string.Join(",", Protobot.Online.Cosmetics.Owned); }
if (w[0] == "hang") {
    var p = Part(w[1]); if (p == null) return "no part " + w[1];
    var b = p.GetComponent<UnityEngine.Renderer>().bounds;
    var top = new UnityEngine.Vector3(b.center.x, b.max.y, b.max.z + 0.05f);   // (the top of its +z side)
    Protobot.Online.PartCharms.Hang(p, Protobot.Online.Cosmetics.Find(w[2]), p.transform.InverseTransformPoint(top));
    return "hung on " + p.name + " at " + top + " token " + Protobot.Motion.Dynamics.Token(p, "charms");
}
if (w[0] == "off") { var p = Part(w[1]); Protobot.Online.PartCharms.TakeOff(p, 0); return "token " + Protobot.Motion.Dynamics.Token(p, "charms"); }
if (w[0] == "cam") {   // "cam PREFIX DIST PITCH YAW": the camera on that part
    var p = Part(w[1]); var c = p.GetComponent<UnityEngine.Renderer>().bounds.center;
    System.Func<int, float> F = i => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture);
    Protobot.PivotCamera.Main.SetTransform(c, new UnityEngine.Vector3(F(3), F(4), 0f), -F(2)); return "cam on " + p.name;
}
if (w[0] == "place") { Protobot.Online.PartCharms.BeginPlacing(Protobot.Online.Cosmetics.Find(w[1])); return "placing " + Protobot.Online.PartCharms.Placing?.name; }
if (w[0] == "stop") { Protobot.Online.PartCharms.StopPlacing(); return "stopped"; }
if (w[0] == "catalog") {
    var hits = "";
    foreach (var n0 in Protobot.Interface.PartsCatalog.Nodes) foreach (var l in n0.Leaves()) if (l.action != null && l.action.StartsWith("charm:")) hits += l.name + "(" + (Protobot.Motion.StrandIcons.For(l.action) != null) + ") ";
    return "catalog charms: " + hits;
}
if (w[0] == "undo") { UnityEngine.Object.FindAnyObjectByType<Protobot.StateSystems.StateSystem>().Undo(); return "undone"; }
var n = 0; var where = "";
foreach (var t in UnityEngine.GameObject.Find("Part Charms")?.GetComponentsInChildren<UnityEngine.Transform>() ?? new UnityEngine.Transform[0]) if (t.name.StartsWith("Charm ")) { n++; where += t.name + "@" + t.Find("Charm model " + t.name.Substring(6))?.position + " "; }
return "charms shown " + n + " used " + Protobot.Online.PartCharms.Used() + " " + where;
