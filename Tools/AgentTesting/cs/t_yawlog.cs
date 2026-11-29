// (Play) records 0.1 s samples while simulating: Temp/yawlog.txt "start" adds a recorder (main body yaw, its speed, the
// stage 1 height over the base, the winch motor's level); "read" returns them.
var cmd = System.IO.File.ReadAllText("Temp/yawlog.txt").Trim();
if (cmd == "start") {
    DG.Tweening.DOTween.Kill("yawlog");
    var lines = new System.Collections.Generic.List<string>();
    var sb = Protobot.Motion.Sandbox.Instance;
    var f = typeof(Protobot.Motion.Sandbox).GetField("bodies", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    var list = ((System.Collections.IEnumerable)f.GetValue(sb)).Cast<object>().ToList();
    var rbF = list[0].GetType().GetField("rb");
    var heavy = list.Select(b => (Rigidbody)rbF.GetValue(b)).Where(r => r != null).OrderByDescending(r => r.mass).First();
    var s1 = Protobot.Builds.Timeline.Find(566); var c1 = s1.GetComponentInChildren<MeshRenderer>().bounds.center;
    var motor = Protobot.Builds.Timeline.Find(PlayerPrefs.GetInt("t_casc_motor")).GetComponent<Protobot.Motion.MotorDrive>();
    var startYaw = heavy.rotation.eulerAngles.y; var startPos = heavy.position;
    System.Action act = () => {
        if (heavy == null) return;
        var h = Protobot.Motion.Sandbox.SimPoint(s1, c1).y - heavy.position.y;
        lines.Add(Time.time.ToString("0.0") + " yaw " + Mathf.DeltaAngle(startYaw, heavy.rotation.eulerAngles.y).ToString("0.0") + " w " + (heavy.angularVelocity.y * Mathf.Rad2Deg).ToString("0") + " pos " + (heavy.position - startPos).ToString("F2") + " s1 " + h.ToString("0.00") + " lvl " + motor.Level.ToString("0.00"));
        System.IO.File.WriteAllLines("Temp/yawlog_out.txt", lines);
    };
    DG.Tweening.TweenSettingsExtensions.SetId(DG.Tweening.TweenSettingsExtensions.SetLoops(DG.Tweening.DOVirtual.DelayedCall(0.1f, () => act(), false), -1), "yawlog");
    return "recording";
}
if (cmd == "stop") { DG.Tweening.DOTween.Kill("yawlog"); return "stopped"; }
return System.IO.File.Exists("Temp/yawlog_out.txt") ? System.IO.File.ReadAllText("Temp/yawlog_out.txt") : "none";
