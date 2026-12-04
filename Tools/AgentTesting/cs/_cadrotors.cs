// every rotor: shaft id, axis point, parts (ids) on it, bearings, motors
var sb = new System.Text.StringBuilder();
foreach (var r in Protobot.Motion.GearTrain.Rotors()) {
    sb.Append(r.Name + " at " + r.start.ToString("F2") + " ax " + r.axis.ToString("F1") + " motors " + r.motors.Count + " fixed " + r.fixedToFrame + " parts:");
    foreach (var p in r.parts) sb.Append(" " + p.GetComponent<Protobot.SavedObject>()?.id + "@" + p.transform.position.ToString("F1"));
    sb.Append(" bearings:");
    foreach (var b in r.bearings) sb.Append(" " + b.part.GetComponent<Protobot.SavedObject>()?.id);
    sb.Append("\n");
}
return sb.ToString();
