// (Play) release smoke test. Temp/smoke.txt: "load NAME" (a sample build, never tied to its file: autosave can't write
// back to it), "go KIND" (Workspace.Switch), "sim" (sandbox running? body count, robot drift since "mark"), "mark",
// "state".
var cmd = System.IO.File.ReadAllText("Temp/smoke.txt").Trim();
var builds = UnityEngine.Object.FindFirstObjectByType<Protobot.Builds.BuildsManager>(FindObjectsInactive.Include);
System.Func<string> State = () => "workspace " + Protobot.Interface.Workspace.Current + " sandbox " + Protobot.Motion.Sandbox.Running
    + " parts " + UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Count(s => !Protobot.Extensions.IsDeleted(s.gameObject))
    + " path '" + builds.buildPath + "'";
if (cmd.StartsWith("load ")) {
    var launch = GameObject.Find("Launch Canvas");
    if (launch != null) foreach (var b in launch.GetComponentsInChildren<UnityEngine.UI.Button>(true)) if (b.name == "Close Button" && b.transform.parent.name == "Splash Screen" && b.gameObject.activeInHierarchy) b.onClick.Invoke();
    if (Protobot.Interface.Workspace.Current != Protobot.Interface.Workspace.Kind.Build) Protobot.Interface.Workspace.Switch(Protobot.Interface.Workspace.Kind.Build);
    Protobot.PartsManager.DestroyLoadedObjects();
    builds.buildPath = "";
    var data = Protobot.Builds.BuildFile.Read(@"C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Sample Builds/" + cmd.Substring(5) + ".pbb");
    Protobot.Builds.SceneBuild.GenerateBuild(data);
    builds.buildPath = "";
    return "loaded " + data.parts.Length + " parts; " + State();
}
if (cmd.StartsWith("go ")) { Protobot.Interface.Workspace.Switch((Protobot.Interface.Workspace.Kind)System.Enum.Parse(typeof(Protobot.Interface.Workspace.Kind), cmd.Substring(3))); return State(); }
if (cmd == "mark" || cmd == "sim") {
    var bodies = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16 && !r.isKinematic).ToList();
    if (bodies.Count == 0) return "no bodies; " + State();
    var heavy = bodies.OrderByDescending(r => r.mass).First();
    var p = heavy.position; var yaw = heavy.rotation.eulerAngles.y;
    if (cmd == "mark") { PlayerPrefs.SetString("t_smoke_mark", p.x + "," + p.y + "," + p.z + "," + yaw); return "marked " + bodies.Count + " bodies"; }
    var m = PlayerPrefs.GetString("t_smoke_mark", "").Split(',').Select(float.Parse).ToArray();
    var moved = m.Length == 4 ? Vector3.Distance(p, new Vector3(m[0], m[1], m[2])) : -1f;
    var turned = m.Length == 4 ? Mathf.Abs(Mathf.DeltaAngle(yaw, m[3])) : -1f;
    return "bodies " + bodies.Count + " moved " + moved.ToString("F3") + "\" turned " + turned.ToString("F2") + " deg; " + State();
}
return State();
