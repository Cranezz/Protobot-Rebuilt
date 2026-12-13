// (Play) Screw-joint wheels: each wheel on a screw axle (Linkage.SpinsOn) and whether its motor's drive system turns it.
// Temp/screwjoint.txt: "check" / "joint" (makes every axle screw a joint screw, as a player might, then check) / "unjoint"
var cmd = System.IO.File.ReadAllText("Temp/screwjoint.txt").Trim();
var screws = new System.Collections.Generic.List<GameObject>();
var wheels = new System.Collections.Generic.List<GameObject>();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
    var go = s.gameObject;
    if (!go.activeInHierarchy || go.GetComponent<Protobot.Screw>() == null) continue;
    foreach (var w in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None))
        if (w.gameObject != go && w.gameObject.activeInHierarchy && Protobot.Motion.Linkage.SpinsOn(go, w.gameObject)) { if (!screws.Contains(go)) screws.Add(go); if (!wheels.Contains(w.gameObject)) wheels.Add(w.gameObject); }
}
if (cmd == "joint" || cmd == "unjoint") {
    foreach (var sc in screws) Protobot.Motion.Dynamics.SetToken(sc, "joint", cmd == "joint" ? "1" : null);
}
var rotors = Protobot.Motion.GearTrain.Rotors();
var text = "axle screws " + screws.Count + ", parts spinning on them " + wheels.Count + "\n";
foreach (var w in wheels) {
    var rotor = rotors.FirstOrDefault(r => r.parts.Contains(w));
    string sys = "no rotor";
    if (rotor != null) {
        var system = Protobot.Motion.GearTrain.SystemOf(rotor, rotors);
        sys = system == null ? "no system" : "system rotors " + system.rotors.Count + " motors " + system.rotors.Sum(r => r.motors.Count) + (system.jammed ? " JAMMED " + system.jamReason : "");
    }
    text += w.GetComponent<Protobot.SavedObject>().id + " -> " + sys + "\n";
}
return text;
