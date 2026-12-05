// (Play) the rotors with an omni wheel: shaft, parts, bearings (with uids), and each bearing's GroupManager neighbours.
var sb = new System.Text.StringBuilder();
System.Func<GameObject, string> N = g => g == null ? "null" : g.name.Replace("(Clone)", "") + "#" + g.GetComponent<Protobot.SavedObject>()?.uid;
foreach (var r in Protobot.Motion.GearTrain.Current()) {
    if (!r.parts.Any(p => p.GetComponent<Protobot.SavedObject>() != null && p.GetComponent<Protobot.SavedObject>().id.StartsWith("OMNI"))) continue;
    sb.Append("ROTOR shaft " + N(r.shaft) + " axis " + r.axis.ToString("F2") + " parts: " + string.Join(", ", r.parts.Select(N)) + "\n");
    foreach (var b in r.bearings) sb.Append("   bearing " + N(b.part) + " neighbours: " + string.Join(", ", Protobot.GroupManager.Neighbours(b.part).Where(x => x != null).Select(N).Take(8)) + "\n");
}
return sb.ToString();
