// (Play, a robot open) Does a top-heavy robot tip as the advanced view says? Temp/wheelie.txt:
//   "load H Z KG"  simulate, then put KG more on the heaviest body at H inches over the floor and Z inches (build front +Z)
//                  from the centre of gravity's foot (its centre of mass and mass changed: a heavy load up there)
//   "margins"      Balance's numbers now
//   "run P F"      full sticks P (-1..1) for F stepped frames, then 0 for 60: pitch (+ nose up), speed and acceleration
//                  every 5 frames, the most it pitched each way and the hardest it sped up
var cmd = System.IO.File.ReadAllText("Temp/wheelie.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
System.Func<int, float> F = i => float.Parse(cmd[i], inv);
var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
System.Action<int> Frames = n => pt.GetMethod("Frames").Invoke(null, new object[] { n });
Rigidbody chassis = null;
if (Protobot.Motion.Sandbox.Instance != null)
    foreach (var body in Protobot.Motion.Sandbox.Instance.Bodies()) {
        var rb = body.Item2;
        if (rb != null && rb.gameObject.layer == 16 && (chassis == null || rb.mass > chassis.mass)) chassis = rb;
    }
System.Func<string> Margins = () => {
    var s = Protobot.Motion.Balance.Measure();
    return s == null ? "no balance" : "cog height " + (s.center.y - s.floor).ToString("F2", inv) + " kg " + (s.grams / 1000f).ToString("F2", inv)
        + " | speedUp " + s.speedUp.ToString("F2", inv) + " g, brake " + s.brake.ToString("F2", inv) + " g, turn " + s.turn.ToString("F2", inv) + " g, tipping " + s.tipping;
};
if (cmd[0] == "load") {
    // (A build just opened needs its screws to connect first, or it simulates as loose parts.)
    if (!Protobot.Motion.Sandbox.Running) { for (var i = 0; i < 30; i++) Frames(10); Protobot.Motion.Sandbox.Begin(); Frames(30); }
    chassis = null;
    foreach (var body in Protobot.Motion.Sandbox.Instance.Bodies()) {
        var rb = body.Item2;
        if (rb != null && rb.gameObject.layer == 16 && (chassis == null || rb.mass > chassis.mass)) chassis = rb;
    }
    var before = Protobot.Motion.Balance.Measure();
    var at = new Vector3(before.center.x, before.floor + F(1), before.center.z) + before.forward * F(2);
    var load = F(3);
    // The body's centre of mass moves to the mix of where it was and the load.
    var com = (chassis.worldCenterOfMass * chassis.mass + at * load) / (chassis.mass + load);
    chassis.mass += load;
    chassis.centerOfMass = chassis.transform.InverseTransformPoint(com);
    Frames(20);
    return "loaded " + load + " kg at " + at.ToString("F1") + " on " + chassis.name + "\n" + Margins();
}
if (cmd[0] == "grip") {   // "grip on|off": the wheels' grip through the gear trains (build 96) or the old way
    typeof(Protobot.Motion.Sandbox).GetField("GripThroughMotors", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, cmd[1] == "on");
    return "grip through motors " + cmd[1];
}
if (cmd[0] == "margins") return Margins();
// "brake P F N": full sticks P for F frames, then let go and log N frames one by one: the robot's speed and its omni
// wheels' surface speed (their spin against the chassis x 1.625").
if (cmd[0] == "brake") {
    var fwd = Protobot.Motion.Balance.Measure().forward;
    var wheels = new System.Collections.Generic.List<Rigidbody>();
    foreach (var body in Protobot.Motion.Sandbox.Instance.Bodies())
        if (body.Item2 != chassis && body.Item1.Any(n => n != null && n.GetComponent<Protobot.SavedObject>() != null && n.GetComponent<Protobot.SavedObject>().id.StartsWith("OMNI"))) wheels.Add(body.Item2);
    var sb = new System.Text.StringBuilder();
    sb.AppendLine("wheel bodies " + wheels.Count);
    Protobot.Motion.Sandbox.TestSticks = () => (new Vector2(0f, F(1)), new Vector2(0f, F(1)));
    Frames((int)F(2));
    Protobot.Motion.Sandbox.TestSticks = () => (Vector2.zero, Vector2.zero);
    var t0 = Time.fixedTime;
    for (var f = 0; f < (int)F(3); f++) {
        Frames(1);
        var v = Vector3.Dot(chassis.linearVelocity, fwd);
        var surface = 0f;
        foreach (var w in wheels) surface += (w.angularVelocity - chassis.angularVelocity).magnitude * 1.625f;
        surface /= Mathf.Max(1, wheels.Count);
        if (f % 3 == 0) sb.AppendLine("t " + (Time.fixedTime - t0).ToString("F3", inv) + " robot " + v.ToString("F1", inv) + " in/s, wheel surface " + surface.ToString("F1", inv) + " in/s");
    }
    Protobot.Motion.Sandbox.TestSticks = null;
    return sb.ToString();
}
if (cmd[0] == "run") {
    var power = F(1);
    var frames = (int)F(2);
    var sb = new System.Text.StringBuilder();
    var fwd = Protobot.Motion.Balance.Measure().forward;
    float upMost = 0f, downMost = 0f, hardest = 0f;
    var lastV = chassis.linearVelocity;
    var lastT = Time.fixedTime;
    System.Action<string, float, int> Phase = (name, p, n) => {
        Protobot.Motion.Sandbox.TestSticks = () => (new Vector2(0f, p), new Vector2(0f, p));
        for (var f = 0; f < n; f += 5) {
            Frames(5);
            var up = chassis.transform.rotation * Vector3.up;
            var pitch = -Mathf.Asin(Mathf.Clamp(Vector3.Dot(up, fwd), -1f, 1f)) * Mathf.Rad2Deg;   // nose up = up leans back
            upMost = Mathf.Max(upMost, pitch); downMost = Mathf.Min(downMost, pitch);
            var v = chassis.linearVelocity;
            var dt = Mathf.Max(1e-4f, Time.fixedTime - lastT);
            var a = Vector3.Dot(v - lastV, fwd) / dt / 386.1f;
            lastV = v; lastT = Time.fixedTime;
            if (Mathf.Abs(a) > Mathf.Abs(hardest)) hardest = a;
            if (f % 10 == 0) sb.AppendLine(name + " f" + f + " pitch " + pitch.ToString("F1", inv) + " speed " + Vector3.Dot(v, fwd).ToString("F1", inv) + " in/s, accel " + a.ToString("F2", inv) + " g");
        }
    };
    Phase("go", power, frames);
    Phase("stop", 0f, 60);
    Protobot.Motion.Sandbox.TestSticks = null;
    sb.AppendLine("most nose up " + upMost.ToString("F1", inv) + "°, most nose down " + downMost.ToString("F1", inv) + "°, hardest " + hardest.ToString("F2", inv) + " g");
    sb.AppendLine(Margins());
    return sb.ToString();
}
return "?";
