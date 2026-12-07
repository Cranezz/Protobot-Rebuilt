// (Play) each rotor of the open build: its system (jammed?), then a 20 degree turn through MotorRunner as TurnDrag does; how far it went
var sb = new System.Text.StringBuilder();
var all = Protobot.Motion.GearTrain.Current();
var arg = System.IO.File.Exists("Temp/turnrot.txt") ? System.IO.File.ReadAllText("Temp/turnrot.txt").Trim() : "info";
for (var i = 0; i < all.Count; i++) {
    var r = all[i];
    var s = Protobot.Motion.GearTrain.SystemOf(r, all);
    sb.Append("R" + i + " " + (r.shaft ? r.shaft.name : "-") + (r.shaft ? r.shaft.transform.position.ToString("F1") : "") + (s == null ? " no system" : " rotors " + s.rotors.Count + " meshes " + s.meshes.Count + " jammed " + s.jammed + " " + s.jamReason));
    if (arg == "turn" + i && s != null) {
        var run = Protobot.Motion.MotorRunner.Begin(s, null, out var refusal);
        if (run == null) sb.Append(" REFUSED " + refusal);
        else { var got = 0f; for (var k = 0; k < 20; k++) got += Protobot.Motion.MotorRunner.Apply(run, 1f); Protobot.Motion.MotorRunner.End(run); sb.Append(" turned " + got.ToString("F1")); }
    }
    sb.Append("\n");
}
return sb.ToString();
