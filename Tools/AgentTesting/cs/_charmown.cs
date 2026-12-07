// Build 166 (Play): charm ownership tests. Temp/charmown.txt: "set ID N" (in-memory count), "hang ID" (on the first plate
// or channel), "state" (tokens, shown charms per part, Used/Left), "tab" (the parts list's Charms tiles and their counts).
var w = System.IO.File.ReadAllText("Temp/charmown.txt").Trim().Split(' ');
var counts = Protobot.Online.Cosmetics.Counts;
if (w[0] == "set") { counts[w[1]] = int.Parse(w[2]); if (int.Parse(w[2]) > 0) Protobot.Online.Cosmetics.Owned.Add(w[1]); else Protobot.Online.Cosmetics.Owned.Remove(w[1]); return "count " + w[1] + " = " + Protobot.Online.Cosmetics.CountOf(w[1]); }
UnityEngine.GameObject part = null;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
    if (s.gameObject.activeInHierarchy && ((s.id ?? "").StartsWith("PLTE") || (s.id ?? "").StartsWith("CCHL"))) { part = s.gameObject; break; }
if (w[0] == "make") { part = Protobot.PartsManager.GeneratePart("PLTE-5-10", new UnityEngine.Vector3(60, 0.2f, 60), UnityEngine.Quaternion.identity); return "made"; }
if (part == null) return "no part";
if (w[0] == "hang") {
    var b = part.GetComponent<UnityEngine.Renderer>().bounds;
    var item = Protobot.Online.Cosmetics.Find(w[1]);
    var refusal = Protobot.Online.PartCharms.Refusal(item);
    Protobot.Online.PartCharms.Hang(part, item, part.transform.InverseTransformPoint(new UnityEngine.Vector3(b.center.x + UnityEngine.Random.Range(-2f, 2f), b.max.y, b.max.z)));
    return "refusal: " + (refusal ?? "none") + " token " + Protobot.Motion.Dynamics.Token(part, "charms");
}
if (w[0] == "state") {
    var res = "";
    foreach (var pair in Protobot.Online.PartCharms.Allowance()) res += pair.Key.id + ": " + string.Concat(System.Linq.Enumerable.Select(pair.Value, b => b ? '1' : '0')) + "\n";
    var drawn = 0;
    foreach (var t in UnityEngine.Object.FindAnyObjectByType<Protobot.Online.PartCharms>().GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.parent == UnityEngine.Object.FindAnyObjectByType<Protobot.Online.PartCharms>().transform) drawn++;
    return res + "drawn " + drawn + "; used " + Protobot.Online.PartCharms.Used() + "; dice left " + Protobot.Online.PartCharms.Left("charm.dice") + " of " + Protobot.Online.Cosmetics.CountOf("charm.dice");
}
return "?";
