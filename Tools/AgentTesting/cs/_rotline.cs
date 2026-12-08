// (Play) each rotor of the lift system: its line (start, axis) and how far each pin of its driven body is off that line.
var keep = System.AppDomain.CurrentDomain.GetData("bigshaft") as UnityEngine.GameObject;
var all = Protobot.Motion.GearTrain.Current();
Protobot.Motion.Rotor best = null; foreach (var x in all) if (x.shaft == keep) best = x;
var run = Protobot.Motion.MotorRunner.Begin(Protobot.Motion.GearTrain.SystemOf(best, all), null, out var refusal);
if (run == null) return "refused " + refusal;
var sb = new System.Text.StringBuilder();
foreach (var d in run.driven) { var body = d.Item1; var rotor = d.Item2;
    sb.Append(rotor.shaft.name + " start " + rotor.start.ToString("F2") + " axis " + rotor.axis.ToString("F2") + " pins:");
    foreach (var pin in run.loops.pins) { if (pin.a != body && pin.b != body) continue; var p = pin.a.Map(pin.point); var off = UnityEngine.Vector3.ProjectOnPlane(p - rotor.start, rotor.axis).magnitude; sb.Append(" " + p.ToString("F2") + " off " + off.ToString("F2") + (run.still.Contains(pin.Other(body)) ? " STILL" : "")); }
    sb.Append(System.Environment.NewLine);
}
Protobot.Motion.MotorRunner.End(run);
return sb.ToString();
