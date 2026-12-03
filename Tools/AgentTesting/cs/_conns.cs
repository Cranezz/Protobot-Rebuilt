// (Play) Temp/conns.txt "off|on" sets HoleDetector.NestedHolesOff; "dump NAME": every screw/shaft's connected parts (by uid)
// to Temp/conns_NAME.txt, and the count.
var cmd = System.IO.File.ReadAllText("Temp/conns.txt").Trim().Split(' ');
if (cmd[0] == "off") { Protobot.HoleDetector.NestedHolesOff = true; return "nested holes off"; }
if (cmd[0] == "on") { Protobot.HoleDetector.NestedHolesOff = false; return "nested holes on"; }
var lines = new System.Collections.Generic.List<string>();
var links = 0;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
    if (s.GetComponentInChildren<Protobot.HoleDetector>() == null) continue;
    var ns = Protobot.GroupManager.Neighbours(s.gameObject).Where(x => x != null).Select(x => x.GetComponent<Protobot.SavedObject>() != null ? x.GetComponent<Protobot.SavedObject>().id + "#" + x.GetComponent<Protobot.SavedObject>().uid : "(" + x.name + ")").OrderBy(x => x).ToList();
    links += ns.Count;
    lines.Add(s.id + "#" + s.uid + ": " + string.Join(", ", ns));
}
lines.Sort();
System.IO.File.WriteAllLines("Temp/conns_" + cmd[1] + ".txt", lines);
return "dumped " + lines.Count + " holders, " + links + " links";
