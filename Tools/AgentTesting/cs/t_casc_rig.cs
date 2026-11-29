// (Play, "THE robot (test copy).pbb" open) finishes the team's railless cascade: Temp/cascrig.txt =
//   lower      moves stage 1 (group of uid 566) down 6", stage 2 (178) down 12", the carriage (116) down 18" (the rope's
//              path round each standoff is clear when they're apart)
//   add        stage 2's bottom standoff (a copy of its top one, uid 473 and its screws/spacer, 11.5" lower), and the winch:
//              a 200 rpm motor on the tower's +z web at the center hole row y 13.29 (body down), a 7" shaft through
//              both tower webs, collars, a winch drum in the middle with its groove at z -1.3
//   string     the rope: drum (spool) -> base top standoff 159 -> stage 1 bottom 674 -> stage 1 top 273 -> stage 2's new
//              bottom -> stage 2 top 473 -> carriage bottom 685 (tied); the winch motor: keys U/J, hold, named "Lift"
//   info       the winch and rope as they are
var cmd = System.IO.File.ReadAllText("Temp/cascrig.txt").Trim();
var sb = new System.Text.StringBuilder();
System.Func<int, GameObject> F = uid => Protobot.Builds.Timeline.Find(uid);
System.Func<GameObject, System.Collections.Generic.List<GameObject>> GroupOf = start => {
    var seen = new System.Collections.Generic.HashSet<GameObject> { start };
    var q = new System.Collections.Generic.Queue<GameObject>(); q.Enqueue(start);
    while (q.Count > 0) { var x = q.Dequeue(); foreach (var n in Protobot.GroupManager.Neighbours(x)) if (n != null && seen.Add(n)) q.Enqueue(n); }
    return seen.Where(g => g.GetComponent<Protobot.SavedObject>() != null).ToList();
};
const float Z = -1.3f;                       // the rope's plane
var shaftAt = new Vector3(-4.43f, 13.29f, 0f);
var webOut = 1.395f;                         // the tower's +z web, outer face
if (cmd == "lower") {
    foreach (var pair in new[] { new[] { 566, 6 }, new[] { 178, 12 }, new[] { 116, 18 } }) {
        var group = GroupOf(F(pair[0]));
        foreach (var p in group) p.transform.position += Vector3.down * pair[1];
        sb.Append("moved " + group.Count + " parts of the group of " + pair[0] + " down " + pair[1] + "\n");
    }
    Physics.SyncTransforms();
    return sb.ToString();
}
if (cmd == "add") {
    var build = new Protobot.Builds.BuildData { version = Application.version };
    var made = new System.Collections.Generic.List<GameObject>();
    foreach (var uid in new[] { 473, 386, 661, 124 }) {
        var data = Protobot.Builds.SceneBuild.PartData(F(uid));
        data.uid = 0; data.yPos -= 11.5f;
        made.Add(Protobot.Builds.SceneBuild.GeneratePart(data, build));
    }
    PlayerPrefs.SetInt("t_casc_b_bottom", made[0].GetComponent<Protobot.SavedObject>().uid > 0 ? Protobot.Builds.Timeline.IdOf(made[0].GetComponent<Protobot.SavedObject>()) : 0);
    sb.Append("stage 2 bottom standoff uid " + PlayerPrefs.GetInt("t_casc_b_bottom") + " at " + made[0].transform.position.ToString("F2") + "\n");
    // the winch motor: its shaft out along -z through the web, its body down
    var motor = Protobot.EditorTools.MotionTestRig.Motor(new Vector3(shaftAt.x, shaftAt.y, webOut), Vector3.back, Vector3.down);
    PlayerPrefs.SetInt("t_casc_motor", Protobot.Builds.Timeline.IdOf(motor.GetComponent<Protobot.SavedObject>()));
    foreach (var dy in new[] { 0.5f, 1.0f }) Protobot.EditorTools.MotionTestRig.Screw(new Vector3(shaftAt.x, shaftAt.y - dy, 1.335f), Vector3.back, "3/8in");
    Protobot.EditorTools.MotionTestRig.Shaft(new Vector3(shaftAt.x, shaftAt.y, -1.1f), Vector3.forward, 7);
    System.Func<string, Vector3, GameObject> OnAxis = (id, center) => {
        var part = Protobot.EditorTools.MotionTestRig.Make(id, center, Quaternion.identity);
        Physics.SyncTransforms();
        var fa = Protobot.Motion.ChainLoop.SprocketFrame(part);
        part.transform.rotation = Quaternion.FromToRotation(fa.Item2, Vector3.forward) * part.transform.rotation;
        Physics.SyncTransforms();
        var fb = Protobot.Motion.ChainLoop.SprocketFrame(part);
        part.transform.position += center - fb.Item1;
        Physics.SyncTransforms();
        return part;
    };
    OnAxis("CLMP-Normal-Normal", new Vector3(shaftAt.x, shaftAt.y, -4.2f));
    var drum = OnAxis("VXADVANCEDGEARS-Winch Drum", new Vector3(shaftAt.x, shaftAt.y, Z + 0.43f));
    PlayerPrefs.SetInt("t_casc_drum", Protobot.Builds.Timeline.IdOf(drum.GetComponent<Protobot.SavedObject>()));
    var db = drum.GetComponentInChildren<MeshRenderer>().bounds;
    OnAxis("CLMP-Normal-Normal", new Vector3(shaftAt.x, shaftAt.y, db.max.z + 0.17f));
    sb.Append("motor uid " + PlayerPrefs.GetInt("t_casc_motor") + " at " + motor.transform.position.ToString("F2") + ", drum box " + db.min.ToString("F2") + " - " + db.max.ToString("F2") + "\n");
    return sb.ToString();
}
System.Func<GameObject, Protobot.Motion.BandPost> Post = part => {
    var c = part.GetComponentInChildren<MeshRenderer>().bounds.center;
    c.z = Z;
    return new Protobot.Motion.BandPost { part = part, local = part.transform.InverseTransformPoint(c), axisLocal = part.transform.InverseTransformDirection(Vector3.forward), radius = 0.144f, what = "standoff" };
};
if (cmd == "string") {
    var drum = F(PlayerPrefs.GetInt("t_casc_drum"));
    var bBottom = F(PlayerPrefs.GetInt("t_casc_b_bottom"));
    var motor = F(PlayerPrefs.GetInt("t_casc_motor"));
    if (drum == null || bBottom == null || motor == null) return "make the parts first (add)";
    var dc = drum.GetComponentInChildren<MeshRenderer>().bounds.center;
    Protobot.Motion.BandPost drumPost;
    if (!Protobot.Motion.StringUi.PostAt(new Ray(new Vector3(dc.x + 3f, dc.y, Z), Vector3.left), out drumPost) || drumPost.part != drum) return "the drum's groove wasn't found";
    // (the ropes already there go: this makes the rigging from scratch)
    foreach (var old in Protobot.Motion.StringLine.All.Where(l => l != null).ToList()) { old.gameObject.SetActive(false); UnityEngine.Object.Destroy(old.gameObject); }
    // Three ropes, as the cascade sample rigs its lift (each in its own plane along the standoffs):
    //   winch: drum -> over the base's top standoff -> stage 1's bottom (lifts stage 1)
    //   cascade 2: tied at the base's top standoff -> over stage 1's top -> stage 2's bottom (stage 2 rises twice as fast)
    //   cascade 3: tied at stage 1's bottom standoff -> over stage 2's top -> the carriage's bottom
    System.Func<GameObject, float, Protobot.Motion.BandPost> PostZ = (part, pz) => {
        var c = part.GetComponentInChildren<MeshRenderer>().bounds.center;
        c.z = pz;
        return new Protobot.Motion.BandPost { part = part, local = part.transform.InverseTransformPoint(c), axisLocal = part.transform.InverseTransformDirection(Vector3.forward), radius = 0.144f, what = "standoff" };
    };
    var kind = Protobot.Motion.StringKind.Of("VEX");
    var generator = Protobot.PartsManager.GetPartType("STRG").GetComponent<Protobot.PartGenerator>();
    var ropes = new System.Collections.Generic.List<System.Collections.Generic.List<Protobot.Motion.StringNode>> {
        new System.Collections.Generic.List<Protobot.Motion.StringNode> { new Protobot.Motion.StringNode { post = drumPost, spool = true }, new Protobot.Motion.StringNode { post = PostZ(F(159), Z) }, new Protobot.Motion.StringNode { post = PostZ(F(674), Z) } },
        new System.Collections.Generic.List<Protobot.Motion.StringNode> { new Protobot.Motion.StringNode { post = PostZ(F(159), -0.3f) }, new Protobot.Motion.StringNode { post = PostZ(F(273), -0.3f) }, new Protobot.Motion.StringNode { post = PostZ(bBottom, -0.3f) } },
        new System.Collections.Generic.List<Protobot.Motion.StringNode> { new Protobot.Motion.StringNode { post = PostZ(F(674), -2.3f) }, new Protobot.Motion.StringNode { post = PostZ(F(473), -2.3f) }, new Protobot.Motion.StringNode { post = PostZ(F(685), -2.3f) } },
    };
    var said = new System.Text.StringBuilder();
    for (var k = 0; k < ropes.Count; k++) {
        var turns = k == 0 ? 4f : 0f;
        var path = Protobot.Motion.StringLine.PathOf(ropes[k], kind, turns);
        if (!path.Valid) return "rope " + (k + 1) + " path: " + path.problem;
        generator.param1.value = kind.key;
        var obj = generator.Generate(ropes[k][0].post.Center, Quaternion.identity);
        var rope = obj.GetComponent<Protobot.Motion.StringLine>();
        rope.Set(ropes[k], path.tight, turns);
        said.Append("rope " + (k + 1) + ": " + rope.Describe().Replace('\n', ' ') + " ways " + string.Join(",", path.ways) + "\n");
    }
    var line = Protobot.Motion.StringLine.All.Last(l => l != null && l.gameObject.activeInHierarchy);
    var m = motor.GetComponent<Protobot.Motion.MotorDrive>();
    m.SetCartridge(200, false);
    Protobot.Motion.Controls.SetName(motor, "Lift");
    Protobot.Motion.Controls.SetHold(motor, true);
    Protobot.Motion.Controls.SetForwardKey(motor, UnityEngine.InputSystem.Key.U);
    Protobot.Motion.Controls.SetReverseKey(motor, UnityEngine.InputSystem.Key.J);
    return said.ToString() + "drum post r " + drumPost.radius.ToString("0.000") + " at " + drumPost.Center.ToString("F2");
}
if (cmd == "info") {
    foreach (var line in Protobot.Motion.StringLine.All) if (line != null) sb.Append("rope " + line.Describe().Replace('\n', ' ') + " turns " + line.turns.ToString("0.00") + " length " + line.length.ToString("0.00") + "\n");
    var motor = F(PlayerPrefs.GetInt("t_casc_motor"));
    if (motor != null) {
        var sys = Protobot.Motion.GearTrain.SystemOf(motor.GetComponent<Protobot.Motion.MotorDrive>());
        sb.Append("motor system: " + (sys == null ? "none" : sys.rotors.Count + " rotors, parts " + string.Join(", ", sys.rotors.SelectMany(r => r.parts).Select(p => p.name).Take(6))) + "\n");
    }
    return sb.ToString();
}
return "unknown " + cmd;
