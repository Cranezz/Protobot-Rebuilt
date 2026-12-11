// Build 182 (Play; Temp/b182.txt): "skins" = a plate per new skin at (200, 0, 200); "charms" = a plate per new charm with
// it hanging at (300, 0, 200); "tracker STAT N" = a pretend stat tracker Gold star (in memory only) hung on its own plate
// at (330, 0, 200); "add STAT N" = StatTrackers.Add; "state"; "clear".
var w = System.IO.File.ReadAllText("Temp/b182.txt").Trim().Split(' ');
var C = Protobot.Online.Cosmetics.Counts;
System.Action<string> Clear = prefix => {
    foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
        if (o.name.StartsWith(prefix)) { o.name = "gone"; o.gameObject.SetActive(false); UnityEngine.Object.Destroy(o.gameObject); }
};
if (w[0] == "clear") { Clear("b182"); return "cleared"; }
if (w[0] == "skins") {
    Clear("b182 skin");
    var ids = new[] { "finish.checker", "finish.dots", "finish.digicamo", "finish.topo", "finish.snake", "finish.tiedye", "finish.circuit", "finish.damascus",
                      "finish.electric", "finish.aurora", "color.flake.orange", "color.candy.purple", "color.brushed.copper", "color.candy.green",
                      "color.chameleon.fire", "color.glitter.blue", "color.pearl.mint" };
    int n = 0;
    foreach (var id in ids) {
        var skin = Protobot.Online.Cosmetics.Find(id);
        var part = Protobot.PartsManager.GeneratePart("PLTE-5-10", new UnityEngine.Vector3(200 + (n % 6) * 4.5f, 0.2f, 200 - (n / 6) * 6.5f), UnityEngine.Quaternion.identity);
        part.name = "b182 skin " + id;
        var r = part.GetComponent<UnityEngine.MeshRenderer>(); var f = part.GetComponent<UnityEngine.MeshFilter>();
        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++) mats[i] = Protobot.Online.PartSkins.MaterialFor(skin, mats[i], f.sharedMesh, part.transform.lossyScale);
        r.sharedMaterials = mats; n++;
    }
    return n + " skins";
}
if (w[0] == "charms") {
    Clear("b182 charm");
    var ids = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Skip(w, 1));
    int n = 0; var said = "";
    foreach (var id in ids) {
        C[id] = 1;
        var part = Protobot.PartsManager.GeneratePart("PLTE-5-10", new UnityEngine.Vector3(300 + n * 4f, 6f, 200), UnityEngine.Quaternion.identity);
        part.name = "b182 charm " + id;
        var b = part.GetComponent<UnityEngine.Renderer>().bounds;
        Protobot.Online.PartCharms.Hang(part, Protobot.Online.Cosmetics.Find(id), part.transform.InverseTransformPoint(new UnityEngine.Vector3(b.center.x, b.min.y - 0.03f, b.center.z)));
        said += Protobot.Motion.Dynamics.Token(part, "charms") + " ";
        n++;
    }
    return said;
}
if (w[0] == "tracker") {
    var id = "charm.star";
    var t = Protobot.Online.Cosmetics.FindTracker("tfake");
    if (t == null) { t = new Protobot.Online.Cosmetics.Tracker { id = "tfake", charm = id, stat = w[1], n = long.Parse(w[2]) }; Protobot.Online.Cosmetics.Trackers.Add(t); }
    C[id] = 2;
    Clear("b182 tracker");
    var part = Protobot.PartsManager.GeneratePart("PLTE-5-10", new UnityEngine.Vector3(330, 6f, 200), UnityEngine.Quaternion.identity);
    part.name = "b182 tracker";
    var b = part.GetComponent<UnityEngine.Renderer>().bounds;
    Protobot.Online.PartCharms.Hang(part, Protobot.Online.Cosmetics.Find(id), part.transform.InverseTransformPoint(new UnityEngine.Vector3(b.center.x, b.min.y - 0.03f, b.center.z)), "tfake");
    return "token " + Protobot.Motion.Dynamics.Token(part, "charms") + " refusal plain " + Protobot.Online.PartCharms.Refusal(Protobot.Online.Cosmetics.Find(id))
           + " | refusal tracker again " + Protobot.Online.PartCharms.Refusal(Protobot.Online.Cosmetics.Find(id), "tfake");
}
if (w[0] == "add") { Protobot.Online.StatTrackers.Add(w[1], double.Parse(w[2])); return "pending " + Protobot.Online.StatTrackers.PendingText(); }
if (w[0] == "state") {
    var hung = Protobot.Online.PartCharms.HungTrackers();
    return "hung trackers " + hung.Count + " " + string.Join(",", System.Linq.Enumerable.Select(hung, h => h.tracker.id + "=" + Protobot.Online.StatTrackers.Value(h.tracker.id)))
           + " | pending " + Protobot.Online.StatTrackers.PendingText() + " | tags " + UnityEngine.GameObject.FindObjectsByType<TMPro.TextMeshPro>(UnityEngine.FindObjectsSortMode.None).Length;
}
return "?";
