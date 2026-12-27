// (Play, a build open) #47: a chain run in Build. Temp/chainrun.txt =
//   "state"        each chain: place, turn, how far its wraps are from their sprockets; each zip tie: drawn or not, how far
//                  its chain end is from the chain's line
//   "run N DEG"    motor N (order of "motors") turned DEG degrees through MotorRunner in 5 degree steps, one undo step
//                  (a fourth word = a picture taken before it stops, seen as Temp/tensshot.txt says)
//   "motors" "undo" "redo"; "run c0 DEG" = the first motor with a chain on it
var cmd = System.IO.File.ReadAllText("Temp/chainrun.txt").Trim().Split(' ');
var o = new System.Text.StringBuilder();
if (cmd[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); return "undone"; }
if (cmd[0] == "redo") { Protobot.StateSystems.StateSystem.instance.Redo(); return "redone"; }
var motors = Protobot.Motion.MotorDrive.Live().ToList();
var runner = typeof(Protobot.Motion.MotorRunner);
var byHand = cmd[0] == "hand";   // "hand c0 DEG": as "run", turned by hand (no motor driving it)
if (byHand) cmd[0] = "run";
if (cmd[0] == "run" && cmd[1][0] == 'c') {   // "run c0 DEG": the first motor that has a chain (the order changes between openings)
    motors = motors.Where(m => { var y = Protobot.Motion.GearTrain.SystemOf(m, Protobot.Motion.GearTrain.Current()); return y != null && y.chains.Count > 0; }).OrderBy(m => m.transform.position.z).ToList();
    cmd[1] = cmd[1].Substring(1);
}
if (cmd[0] == "motors" || cmd[0] == "run") {
    for (var i = 0; i < motors.Count; i++) {
        if (cmd[0] == "run" && i != int.Parse(cmd[1])) continue;
        var sys = Protobot.Motion.GearTrain.SystemOf(motors[i], Protobot.Motion.GearTrain.Current());
        if (sys == null) { o.Append(i + " " + motors[i].Label + " no shaft\n"); continue; }
        o.Append(i + " " + motors[i].Label + " rotors " + sys.rotors.Count + " chains " + sys.chains.Count + " motors " + sys.Motors.Count() + "\n");
        if (cmd[0] == "motors") continue;
        string why;
        var run = Protobot.Motion.MotorRunner.Begin(sys, byHand ? null : motors[i], out why);
        if (run == null) return "refused: " + why;
        o.Append("loops: " + (run.loops != null) + " " + Protobot.Motion.MotorRunner.LoopInfo + "\n");
        if (run.loops != null) foreach (var c in Protobot.Motion.ChainLoop.All)
            if (run.loops.bodyOf.ContainsKey(c.gameObject)) {
                var b = run.loops.bodyOf[c.gameObject];
                o.Append(c.GetComponent<Protobot.SavedObject>().id + " in a body of " + b.objects.Count + " driven " + run.driven.Any(d => d.Item1 == b) + "\n");
            }
        var began = new Dictionary<GameObject, Quaternion>();
        foreach (var c in Protobot.Motion.ChainLoop.All) { began[c.gameObject] = c.transform.rotation; for (var w = 0; w < c.wraps.Count; w++) if (c.PartOf(w) != null) began[c.PartOf(w)] = c.PartOf(w).transform.rotation; }
        float total = float.Parse(cmd[2]), done = 0f, worst = 0f;
        while (Mathf.Abs(done) < Mathf.Abs(total) - 0.01f) {
            var step = Mathf.Sign(total) * Mathf.Min(5f, Mathf.Abs(total - done));
            var got = Protobot.Motion.MotorRunner.Apply(run, step);
            done += got;
            foreach (var c in Protobot.Motion.ChainLoop.All) for (var w = 0; w < c.wraps.Count; w++) if (c.PartOf(w) != null)
                worst = Mathf.Max(worst, Vector3.ProjectOnPlane(Protobot.Motion.ChainLoop.SprocketFrame(c.PartOf(w)).Item1 - c.transform.TransformPoint(c.wraps[w].center), c.transform.forward).magnitude);
            if (Mathf.Abs(got) < Mathf.Abs(step) * 0.9f) break;
        }
        if (cmd.Length > 3) {   // a picture while it's still running, from the view in Temp/tensshot.txt
            System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor").GetMethod("Frames").Invoke(null, new object[] { 3 });
            var v = System.IO.File.ReadAllText("Temp/tensshot.txt").Trim().Split(' ').Take(6).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var cam = Camera.main; var oldPos = cam.transform.position; var oldRot = cam.transform.rotation; var ortho = cam.orthographic;
            cam.orthographic = false; cam.transform.position = new Vector3(v[0], v[1], v[2]); cam.transform.LookAt(new Vector3(v[3], v[4], v[5]));
            var rt = new RenderTexture(1280, 800, 24); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old;
            RenderTexture.active = rt; var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0); tex.Apply(); RenderTexture.active = null;
            System.IO.File.WriteAllBytes(cmd[3], tex.EncodeToPNG()); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
            cam.transform.SetPositionAndRotation(oldPos, oldRot); cam.orthographic = ortho;
        }
        Protobot.Motion.MotorRunner.End(run);
        o.Append("turned " + done.ToString("0.0") + ", a chain's wraps were off their sprockets by at most " + worst.ToString("0.000") + " on the way\n");
        foreach (var c in Protobot.Motion.ChainLoop.All) {
            var turns = new List<string>();
            for (var w = 0; w < c.wraps.Count; w++) if (c.PartOf(w) != null) turns.Add(Quaternion.Angle(began[c.PartOf(w)], c.PartOf(w).transform.rotation).ToString("0"));
            o.Append("  " + c.family.key + " chain itself turned " + Quaternion.Angle(began[c.gameObject], c.transform.rotation).ToString("0.0") + ", its sprockets " + string.Join(",", turns.ToArray()) + "\n");
        }
    }
    return o.ToString();
}
o.Append("parts " + Protobot.PartsManager.FindLoadedObjects().Count() + "\n");
foreach (var c in Protobot.Motion.ChainLoop.All) {
    if (c == null || Protobot.Extensions.IsDeleted(c.gameObject)) continue;
    var off = new List<string>();
    for (var w = 0; w < c.wraps.Count; w++) {
        var part = c.PartOf(w);
        if (part == null) { off.Add("none"); continue; }
        var gap = Protobot.Motion.ChainLoop.SprocketFrame(part).Item1 - c.transform.TransformPoint(c.wraps[w].center);
        off.Add(Vector3.ProjectOnPlane(gap, c.transform.forward).magnitude.ToString("0.000") + "/" + Vector3.Dot(gap, c.transform.forward).ToString("0.00"));   // in its plane / along its axle
    }
    o.Append(c.family.key + " at " + c.transform.position.ToString("F2") + " turned " + c.transform.eulerAngles.ToString("F1") + " wraps off " + string.Join(",", off.ToArray()) + " found " + c.Sprockets().Count + " valid " + (c.Path != null && c.Path.Valid) + " links " + (c.Path == null ? 0 : c.Path.links) + " phase " + c.phase.ToString("0.00") + "\n");
}
int drawn = 0, total2 = 0;
foreach (var z in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ZipTie>(FindObjectsSortMode.None)) {
    if (Protobot.Extensions.IsDeleted(z.gameObject)) continue;
    total2++;
    var ok = z.Shape != null && z.Shape.Valid;
    if (ok) drawn++;
    var s = "tie " + (ok ? "drawn" : "NOT ");
    foreach (var p in z.posts) {
        var ch = p.part == null ? null : p.part.GetComponent<Protobot.Motion.ChainLoop>();
        s += " [" + (p.part == null ? "none" : ch != null ? "chain" : p.part.GetComponent<Protobot.SavedObject>() != null ? p.part.GetComponent<Protobot.SavedObject>().id : p.part.name);
        if (ch != null && ch.Path != null) {
            var flat = ch.ToFlat(p.Center); var best = 99f; var L = ch.Path.length;
            for (var k = 0; k < 2000; k++) best = Mathf.Min(best, Vector2.Distance(flat, ch.Path.At(L * k / 2000f)));
            s += " " + best.ToString("0.00") + "\" off its line";
        }
        s += "]";
    }
    if (z.posts.Count > 1) s += " ends " + (z.posts[0].Center - z.posts[1].Center).magnitude.ToString("0.00") + "\" apart";
    if (!ok && z.Shape != null) s += " " + z.Shape.problem;
    o.Append(s + "\n");
}
o.Append("ties drawn " + drawn + " of " + total2);
return o.ToString();
