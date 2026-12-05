var s = "";
foreach (var r in Protobot.Motion.GearTrain.Rotors()) {
    if (!r.parts.Any(p => p.name.Contains("Wheel"))) continue;
    s += "rotor shaft " + r.shaft.name + " at " + r.shaft.transform.position.ToString("F2") + " parts " + string.Join(",", r.parts.Select(p => p.name.Replace("(Clone)", ""))) + " bearings " + string.Join(",", r.bearings.Select(b => b.part.name.Replace("(Clone)", ""))) + " motors " + r.motors.Count + "\n";
}
var wheels = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id.Contains("Traction")).ToList();
foreach (var w in wheels) s += "wheel at " + w.transform.position.ToString("F2") + " nbrs " + string.Join(",", Protobot.GroupManager.Neighbours(w.gameObject).Select(n => n.name.Replace("(Clone)", ""))) + "\n";
return s;
