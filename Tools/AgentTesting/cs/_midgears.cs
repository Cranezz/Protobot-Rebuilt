// every gear: teeth, centre, the gears near it (distance vs the pitch-circle sum) and whether its rotor's system has a motor
var gears = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.id.StartsWith("GEAR-")).ToList();
var rotors = Protobot.Motion.GearTrain.Current();
var sb = new System.Text.StringBuilder();
foreach (var g in gears) {
    var t = Protobot.Motion.GearTrain.Teeth(g.gameObject, out _);
    var c = g.GetComponent<Renderer>().bounds.center;
    var rotor = rotors.FirstOrDefault(r => r.parts.Contains(g.gameObject));
    var sys = rotor != null ? Protobot.Motion.GearTrain.SystemOf(rotor, rotors) : null;
    sb.Append(g.id + "#" + g.uid + " at " + c.ToString("F2") + " rotor " + (rotor != null) + " motors " + (sys != null ? sys.rotors.Sum(r => r.motors.Count) : -1) + "\n");
    foreach (var o in gears) {
        if (o == g) continue;
        var oc = o.GetComponent<Renderer>().bounds.center;
        var ot = Protobot.Motion.GearTrain.Teeth(o.gameObject, out _);
        var d = (oc - c).magnitude;
        if (d < 3f) sb.Append("    " + o.id + "#" + o.uid + " apart " + d.ToString("0.000") + " pitch sum " + ((t + ot) / 48f).ToString("0.000") + " axial " + Mathf.Abs(oc.z - c.z).ToString("0.00") + "\n");
    }
}
return sb.ToString();
