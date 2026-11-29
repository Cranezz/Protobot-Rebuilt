// (Play) zip tie use cases on a test rig at (100, 0, 100). Temp/zip.txt =
//   "rig"            a C-channel, a V5 cable and tubing along its top, two standoffs touching, a shaft, a distance
//                    sensor beside the channel, a cylinder 3" off it
//   "tie CASE"       ties through the tool's own code: cable (one click on the cable), tube, bundle (cable + tubing),
//                    standoffs (two together), collar (round the shaft), sensor (the sensor to the channel), loose (the
//                    cylinder to the channel, 1" of slack), member (the cable where the channel has no holes beside it)
//   "list"           every zip tie: size, loop, what it holds
//   "shot NAME X Y Z PITCH YAW DIST"   aims the camera and saves Temp/NAME.png
var cmd = System.IO.File.ReadAllText("Temp/zip.txt").Trim().Split(' ');
var ci = System.Globalization.CultureInfo.InvariantCulture;
var o = new System.Text.StringBuilder();
System.Func<string, GameObject> Named = n => GameObject.Find("ZipRig " + n);
var origin = new Vector3(100f, 0f, 100f);
if (cmd[0] == "rig") {
    foreach (var t in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ZipTie>(FindObjectsSortMode.None)) UnityEngine.Object.Destroy(t.gameObject);
    foreach (var g in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("ZipRig ")).Select(t => t.gameObject).ToList()) UnityEngine.Object.Destroy(g);
    System.Func<string, string, Vector3, Quaternion, GameObject> Make = (name, id, at, turn) => { var p = Protobot.EditorTools.MotionTestRig.Make(id, at, turn); p.name = "ZipRig " + name; return p; };
    var ch = Make("channel", "CCHL-1x2-25", origin + new Vector3(0, 0.5f, 0), Quaternion.Euler(-90, 0, 0));
    Physics.SyncTransforms();
    var b = ch.GetComponentInChildren<Renderer>().bounds;
    var along = b.size.x > b.size.z ? Vector3.right : Vector3.forward;
    var across = Vector3.Cross(Vector3.up, along);
    var top = b.max.y;
    o.Append("channel box " + b.min.ToString("F2") + " - " + b.max.ToString("F2") + " along " + along + "\n");
    System.Func<string, string, Vector3, Vector3, GameObject> Cable = (name, id, from, to) => {
        var gen = Protobot.PartsManager.GetPartType(id.Split('-')[0]).GetComponent<Protobot.PartGenerator>();
        Protobot.PartsManager.SetParams(gen, id);
        var obj = gen.Generate(from, Quaternion.identity);
        obj.name = "ZipRig " + name;
        var tube = obj.GetComponent<Protobot.Motion.PneumaticTube>();
        tube.nodes.Clear();
        tube.nodes.Add(Protobot.Motion.PneumaticTube.Node(obj.transform, ch, from, Vector3.zero, Protobot.Motion.TubeNode.Point, 0f));
        tube.nodes.Add(Protobot.Motion.PneumaticTube.Node(obj.transform, ch, to, Vector3.zero, Protobot.Motion.TubeNode.Point, 0f));
        tube.Refresh(true);
        tube.Save();
        return obj;
    };
    var mid = new Vector3(b.center.x, top, b.center.z);
    Cable("cable", "WIRE-V5", mid - along * 5f + Vector3.up * 0.05f, mid + along * 5f + Vector3.up * 0.05f);
    Cable("tube", "PTUB-4mm", mid - along * 5f - across * 0.4f + Vector3.up * 0.08f, mid + along * 5f - across * 0.4f + Vector3.up * 0.08f);
    Make("standoff1", "SNDF-2.00in", mid + along * 8f + Vector3.up * 1f + across * 0.6f, Quaternion.LookRotation(Vector3.up));
    Make("standoff2", "SNDF-2.00in", mid + along * 8f + Vector3.up * 1f + across * 0.6f + along * 0.29f, Quaternion.LookRotation(Vector3.up));
    Make("shaft", "SHFT-Normal-4", mid - along * 8f + Vector3.up * 2.5f, Quaternion.LookRotation(along));
    var sensor = Make("sensor", "VXSENSORS-Distance Sensor", mid - along * 2f + across * 1.7f, Quaternion.identity);
    Physics.SyncTransforms();
    var sbox = sensor.GetComponentInChildren<Renderer>().bounds;
    sensor.transform.position += new Vector3(0f, b.min.y - sbox.min.y, Vector3.Dot(across, Vector3.forward) > 0f ? b.max.z - sbox.min.z : b.min.z - sbox.max.z);
    Make("cylinder", "PNMT-50mm", mid + along * 8f, Quaternion.identity);
    Physics.SyncTransforms();
    foreach (var n in new[] { "standoff1", "standoff2", "shaft", "sensor", "cylinder", "cable", "tube" }) {
        var g = Named(n);
        var r = g != null ? g.GetComponentInChildren<Renderer>() : null;
        o.Append(n + " " + (g == null ? "missing" : r == null ? "no renderer" : r.bounds.min.ToString("F2") + " - " + r.bounds.max.ToString("F2")) + "\n");
    }
    PlayerPrefs.SetString("t_zip_along", along.x.ToString(ci) + "," + along.z.ToString(ci));
    return o.ToString();
}
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
if (cmd[0] == "tie") {
    var al = PlayerPrefs.GetString("t_zip_along").Split(',').Select(x => float.Parse(x, ci)).ToArray();
    var along = new Vector3(al[0], 0, al[1]);
    var across = Vector3.Cross(Vector3.up, along);
    Protobot.Motion.ZipTieTool.Begin();
    var tool = UnityEngine.Object.FindFirstObjectByType<Protobot.Motion.ZipTieTool>();
    var zs = (Protobot.Motion.ZipTieUi.Settings)typeof(Protobot.Motion.ZipTieTool).GetField("settings", flags).GetValue(null);
    zs.loose = cmd[1] == "loose";
    zs.looseBy = 1f;
    zs.flap = false;
    System.Func<Vector3, Vector3, Protobot.Motion.BandPost> At = (p, dir) => {
        Protobot.Motion.BandPost post;
        return Protobot.Motion.ZipTieTool.ThingAt(new Ray(p - dir * 6f, dir), out post) ? post : null;
    };
    System.Func<string, Vector3> Mid = n => Named(n).GetComponentInChildren<Renderer>().bounds.center;
    var chb = Named("channel").GetComponentInChildren<Renderer>().bounds;
    var posts = new System.Collections.Generic.List<Protobot.Motion.BandPost>();
    var cablePoint = new Vector3(chb.center.x, chb.max.y, chb.center.z) - along * 2.3f;
    if (cmd[1] == "cable") {
        var c = At(cablePoint + Vector3.up * 0.06f, Vector3.down);
        o.Append("cable post: " + (c == null ? "none" : c.what) + "\n");
        posts = Protobot.Motion.ZipTieTool.CableTie(c);
    }
    else if (cmd[1] == "tube") {
        var c = At(cablePoint - across * 0.4f + along * 1.7f + Vector3.up * 0.08f, Vector3.down);
        o.Append("tube post: " + (c == null ? "none" : c.what) + "\n");
        posts = Protobot.Motion.ZipTieTool.CableTie(c);
    }
    else if (cmd[1] == "member") {
        var c = At(cablePoint + along * 3.25f + Vector3.up * 0.06f, Vector3.down);
        var holes = Named("channel").GetComponentsInChildren<Protobot.HoleCollider>(true);
        foreach (var h in holes) h.gameObject.SetActive(false);
        posts = Protobot.Motion.ZipTieTool.CableTie(c);
        foreach (var h in holes) h.gameObject.SetActive(true);
    }
    else if (cmd[1] == "bundle") {
        posts.Add(At(cablePoint + along * 4.5f + Vector3.up * 0.06f, Vector3.down));
        posts.Add(At(cablePoint + along * 4.5f - across * 0.4f + Vector3.up * 0.09f, Vector3.down));
    }
    else if (cmd[1] == "standoffs") {
        posts.Add(At(Mid("standoff1") - across * 3f, across));
        posts.Add(At(Mid("standoff2") - across * 3f, across));
    }
    else if (cmd[1] == "collar") posts.Add(At(Mid("shaft") + Vector3.up * 3f, Vector3.down));
    else if (cmd[1] == "sensor") {
        var sm = Named("sensor").GetComponentInChildren<Renderer>().bounds;
        posts.Add(At(new Vector3(sm.center.x, sm.max.y - 0.05f, sm.center.z) + across * 3f, -across));
        posts.Add(At(new Vector3(chb.center.x, chb.max.y - 0.1f, chb.center.z) - along * 2f - across * 3f, across));
        posts.Add(At(new Vector3(chb.center.x, chb.min.y + 0.1f, chb.center.z) - along * 2f - across * 3f, across));
    }
    else if (cmd[1] == "loose") {
        posts.Add(At(Mid("cylinder") - Vector3.right * 2f + Vector3.up * 3f, Vector3.down));
        posts.Add(At(new Vector3(chb.center.x, chb.max.y, chb.center.z) + along * 5.8f + across * 0.35f + Vector3.up * 3f, Vector3.down));
    }
    o.Append("posts: " + (posts == null ? "none" : string.Join(" | ", posts.Select(p => p == null ? "null" : (p.what ?? "?") + " r " + p.radius.ToString("0.000") + (p.hole ? " hole" : "")))) + "\n");
    if (posts != null && posts.Count > 0 && posts.All(p => p != null)) {
        var ok = (bool)typeof(Protobot.Motion.ZipTieTool).GetMethod("Make", flags).Invoke(tool, new object[] { posts, null });
        o.Append("made " + ok + "\n");
    }
    Protobot.Motion.ZipTieTool.Stop();
    return o.ToString();
}
if (cmd[0] == "list") {
    foreach (var t in Protobot.Motion.ZipTie.All) o.Append(t.GetComponent<Protobot.SavedObject>().id + ": " + t.Describe().Replace("\n", " / ") + " · posts " + t.posts.Count + "\n");
    return o.ToString();
}
if (cmd[0] == "shot") {
    foreach (var i in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Intro>(FindObjectsSortMode.None)) UnityEngine.Object.Destroy(i.gameObject);
    var v = cmd.Skip(2).Select(x => float.Parse(x, ci)).ToArray();
    Protobot.PivotCamera.Main.SetTransform(new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], 0f), -v[5]);
    UnityEditor.EditorApplication.isPaused = false;
    UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + cmd[1] + ".png"));
    return "shot";
}
return "?";
