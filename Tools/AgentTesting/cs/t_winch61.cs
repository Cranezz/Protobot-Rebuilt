// (Play) #61: a string wound on a spacer on a turning shaft (a winch with no drum). With the report's build open
// (cs/t_openfile.cs), Temp/w61.txt: "probe" = the player's three clicks (a 3/8" nylon spacer on the winch shaft, the top
// pulley, a standoff) as the String tool sees them: each post's part, whether it winds, the shaft it's on; then the route
// as Make marks it / "clear" = takes out every string (first) / "make" = puts that string in the build (as Done does) / "strings" = each string's ends and spool flags
// / "sim" / "drive P" (the winch shaft's motors at P, -1..1) / "read" (the drum's turns now, how far the far end's standoff
// has moved from where it's built, the pull) / "stop".
var cmd = System.IO.File.Exists("Temp/w61.txt") ? System.IO.File.ReadAllText("Temp/w61.txt").Trim().Split(' ') : new[] { "probe" };
var o = new System.Text.StringBuilder();
var clicks = new[] {
    new Vector3(-19.954f, 32.084f, -31.439f), new Vector3(-14.289f, 8.421f, -31.397f),   // the spacer
    new Vector3(-18.369f, 23.782f, -31.418f), new Vector3(-12.369f, 20.782f, -31.418f),  // the pulley
    new Vector3(-16.671f, 21.909f, -29.861f), new Vector3(-12.37f, 7.086f, -31.547f),    // the 3" standoff
};
if (cmd[0] == "clear") {   // (before "make": the player's own string, not wound; strings in the way of the clicks)
    foreach (var old in Protobot.Motion.StringLine.All.ToArray()) if (old != null) UnityEngine.Object.Destroy(old.gameObject);
    return "cleared";
}
var route = new System.Collections.Generic.List<Protobot.Motion.StringNode>();
for (var k = 0; k + 1 < clicks.Length; k += 2) {
    var eye = clicks[k]; var at = clicks[k + 1];
    if (k == 2) {   // (the pulley: aimed at its middle from the side, the player's camera ray reads differently stepped)
        GameObject pulley = null;
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.name.StartsWith("Pulley") && (r.bounds.center - at).magnitude < 0.6f) pulley = r.gameObject;
        if (pulley != null) { at = pulley.GetComponent<Renderer>().bounds.center + Vector3.up * 0.4f; eye = at + new Vector3(-6f, 0f, 0f); }
    }
    var dir = (at - eye).normalized;
    Protobot.Motion.BandPost post;
    if (!Protobot.Motion.StringUi.PostAt(new Ray(eye, dir), out post) || post == null) {
        // (the pulley as the player's saved strings have it, attached as reopening a build does)
        if (k == 2) post = Protobot.Motion.StringLine.Attach(new Vector3(-12.3f, 20.482f, -31.4f), new Vector3(0f, -0.0011f, 1f), 0.3212f, false, null);
        else { o.Append("no post at " + at + "\n"); continue; }
    }
    route.Add(new Protobot.Motion.StringNode { post = post });
}
if (cmd[0] == "probe" || cmd[0] == "make") {
    foreach (var n in route) {
        var p = n.post;
        o.Append((p.part != null ? p.part.name : "none") + " what " + p.what + " r " + p.radius.ToString("F4") + " round " + n.Round + " at " + p.Center.ToString("F3") + " axis " + p.Axis.ToString("F3")
                 + " drum " + Protobot.Motion.StringUi.IsDrum(p) + "\n");
        if (p.part == null) continue;
        foreach (var r in Protobot.Motion.GearTrain.Current()) {
            if (r.parts.Contains(p.part)) o.Append("   turns with " + r.Name + " motors " + r.motors.Count + "\n");
            if (r.bearings.Exists(b => b.part == p.part)) o.Append("   a bearing of " + r.Name + " motors " + r.motors.Count + " parts " + r.parts.Count + "\n");
        }
    }
    Protobot.Motion.StringUi.MarkSpools(route);
    o.Append("route spools: " + string.Join(",", route.ConvertAll(n => n.spool ? "S" : "-")) + "\n");
}
if (cmd[0] == "make") {
    var kind = Protobot.Motion.StringKind.Of("VEX");
    var turns = Protobot.Motion.StringUi.FirstTurns(route);
    var path = Protobot.Motion.StringLine.PathOf(route, kind, turns);
    if (!path.Valid) return o + "path not valid: " + path.problem;
    var type = Protobot.PartsManager.GetPartType("STRG");
    var generator = type.GetComponent<Protobot.PartGenerator>();
    generator.param1.value = kind.key;
    var obj = generator.Generate(route[0].post.Center, Quaternion.identity);
    obj.GetComponent<Protobot.Motion.StringLine>().Set(route, path.tight + 0.25f, turns);
    o.Append("made " + obj.name + " wound " + path.wound.ToString("F3") + "\n");
}
if (cmd[0] == "strings") {
    foreach (var line in Protobot.Motion.StringLine.All) {
        if (line == null || Protobot.Extensions.IsDeleted(line.gameObject) || line.nodes.Count < 2) continue;
        var a = line.nodes[0]; var b = line.nodes[line.nodes.Count - 1];
        o.Append(line.name + " length " + line.length.ToString("F3") + " turns " + line.turns.ToString("F3") + " | first " + (a.post.part != null ? a.post.part.name : "none") + (a.spool ? " SPOOL" : "") + " drum " + Protobot.Motion.StringUi.IsDrum(a.post)
                 + " | last " + (b.post.part != null ? b.post.part.name : "none") + (b.spool ? " SPOOL" : "") + " | " + line.Describe().Replace("\n", " / ") + "\n");
    }
}
Protobot.Motion.StringLine winch = null;
foreach (var line in Protobot.Motion.StringLine.All) if (line != null && !Protobot.Extensions.IsDeleted(line.gameObject) && line.nodes.Count > 1 && line.nodes[0].spool) winch = line;
System.Collections.Generic.List<Protobot.Motion.MotorDrive> motors = new System.Collections.Generic.List<Protobot.Motion.MotorDrive>();
if (winch != null) {
    var rotors = Protobot.Motion.GearTrain.Current();
    var rotor = rotors.Find(r => r.parts.Contains(winch.nodes[0].post.part));
    if (rotor != null) motors.AddRange(Protobot.Motion.GearTrain.SystemOf(rotor, rotors).Motors);
}
if (cmd[0] == "sim") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "simulating " + Protobot.Motion.Sandbox.Running + ", winch motors " + motors.Count; }
if (cmd[0] == "stop") { foreach (var m in motors) m.Manual = 0f; if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
if (cmd[0] == "drive") {   // "drive P [i]": all the winch's motors at P, or only motor i (the others stopped)
    for (var k = 0; k < motors.Count; k++) motors[k].Manual = cmd.Length > 2 && int.Parse(cmd[2]) != k ? 0f : float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture);
    return "winch motors " + motors.Count + " at " + cmd[1] + (cmd.Length > 2 ? " (only " + cmd[2] + ")" : "");
}
if (cmd[0] == "read") {
    if (winch == null) return "no winch string";
    var end = winch.nodes[winch.nodes.Count - 1].post;
    var built = end.Center;
    var now = Protobot.Motion.Sandbox.Running && end.part != null ? Protobot.Motion.Sandbox.SimPoint(end.part, built) : built;
    var sims = Protobot.Motion.Sandbox.Strings().FindAll(x => x.line == winch);
    o.Append("t " + Time.time.ToString("0.00") + " sim " + Protobot.Motion.Sandbox.Running + " turns " + winch.TurnsNow.ToString("F2") + " end moved " + (now - built).ToString("F2")
             + (sims.Count > 0 ? " joints " + sims[0].moving + " pull " + sims[0].tension.ToString("F1") + " lbf slack " + sims[0].slack.ToString("F2") + " broken " + sims[0].broken : " (not simulated)") + " motors " + string.Join(",", motors.ConvertAll(m => m.name + " cmd " + m.Command.ToString("F2") + " man " + m.Manual.ToString("F2") + " lvl " + m.Level.ToString("F2") + " fwd " + Protobot.Motion.Controls.ForwardKey(m.gameObject))) + "\n");
}
return o.ToString();
