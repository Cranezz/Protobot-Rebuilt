// (Play) #21 on a shaft gear pair. Temp/cutlift.txt: "load" (Motion Parts Test), "saw ID OFF" (the first part with that id cut
// through its middle by the saw, the half facing its partner kept, the other half deleted), "info ID", "turn ID DEG"
// (MotorRunner by hand on the partner's rotor), "sim", "stop".
var cmd = System.IO.File.ReadAllText("Temp/cutlift.txt").Trim();
var f = cmd.Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
var all = new System.Collections.Generic.List<Protobot.SavedObject>(UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None));
if (f[0] == "load") {
  var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
  Protobot.Motion.Sandbox.Stop();
  Protobot.PartsManager.DestroyLoadedObjects();
  var data = Protobot.Builds.BuildFile.Read(@"C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Sample Builds/Motion Parts Test.pbb");
  Protobot.Builds.SceneBuild.GenerateBuild(data);
  return "parts " + data.parts.Length;
}
var id = f.Length > 1 ? f[1].Replace("_", " ") : "";
GameObject gear = null;
foreach (var s in all) if (s.id == id && s.gameObject.layer != 12) { gear = s.gameObject; break; }
if (gear == null) return "no " + id;
var rotors = Protobot.Motion.GearTrain.Rotors();
Protobot.Motion.Rotor mine = null;
foreach (var r in rotors) if (r.parts.Contains(gear)) mine = r;
System.Func<string> Info = () => {
  var r2 = "";
  foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) { if (s.id != id || s.gameObject.layer == 12) continue;
    Protobot.Motion.Rotor rr = null; foreach (var r in rotors) if (r.parts.Contains(s.gameObject)) rr = r;
    var sys = rr != null ? Protobot.Motion.GearTrain.SystemOf(rr, rotors) : null;
    r2 += s.name + "@" + s.transform.position.ToString("F1") + " holes " + Protobot.Tools.PartDrilling.Holes(s.gameObject).Count + " rotor " + (rr != null) + " sys " + (sys != null ? sys.rotors.Count : -1) + " jam " + (sys != null && sys.jammed) + " " + (sys != null ? sys.jamReason : "") + " | "; }
  return r2;
};
if (f[0] == "info") return Info();
if (mine == null) return "gear has no rotor: " + Info();
GameObject next = null; var nd = 1e9f;
foreach (var r in rotors) if (r != mine) foreach (var g in r.gears) foreach (var mg in mine.gears) if (Protobot.Motion.GearTrain.Meshes(mg, g)) { next = g.part; }
if (next == null) return "no partner: " + Info();
if (f[0] == "saw") {
  var c = gear.GetComponent<Renderer>().bounds.center;
  var toward = Vector3.ProjectOnPlane(next.GetComponent<Renderer>().bounds.center - c, mine.axis).normalized;
  var center = mine.start + mine.axis * Vector3.Dot(c - mine.start, mine.axis);
  var off = f.Length > 2 ? float.Parse(f[2], inv) : 0f;
  var saw = UnityEngine.Object.FindAnyObjectByType<Protobot.Tools.PartSaw>(FindObjectsInactive.Include);
  var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
  var T = typeof(Protobot.Tools.PartSaw);
  T.GetField("part", bf).SetValue(saw, gear);
  T.GetField("center", bf).SetValue(saw, center + toward * off);
  T.GetField("normal", bf).SetValue(saw, toward);
  T.GetMethod("ApplyCut", bf).Invoke(saw, null);
  // delete the far half (the piece whose middle is away from the partner)
  var gone = "";
  foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
    if (s.id != id || s.gameObject.layer == 12 || s.gameObject == gear) continue;
    var cc = s.GetComponent<Renderer>().bounds.center;
    if (Vector3.Dot(cc - center, toward) < 0 && (cc - center).magnitude < 3f) { new Protobot.StateSystems.ObjectElement(s.gameObject).ApplyExistence(false); gone = s.name; }
  }
  return "sawn, deleted " + gone + " partner " + next.name;
}
return "?";
