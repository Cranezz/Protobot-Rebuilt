// (Play) Cut lift gears (#21). Temp/cutgear.txt: "load" (6-motor drive), "cut KEEP" (the front-left 60T cut through its
// middle along its axle; KEEP = toward|away from the next gear), "info" (holes, rotor, the left train's rotors), "save".
var cmd = System.IO.File.ReadAllText("Temp/cutgear.txt").Trim();
var f = cmd.Split(' ');
var all = new System.Collections.Generic.List<Protobot.SavedObject>(UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None));
System.Func<string, float, float, GameObject> Pick = (prefix, side, z) => { GameObject best = null; var bd = 1e9f; foreach (var s in all) { if (s.id == null || !s.id.StartsWith(prefix)) continue; var c = s.GetComponent<Renderer>() != null ? s.GetComponent<Renderer>().bounds.center : s.transform.position; if (Mathf.Sign(c.x) != side) continue; var d = Mathf.Abs(c.z - z); if (d < bd) { bd = d; best = s.gameObject; } } return best; };
if (f[0] == "load") {
  var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
  Protobot.Motion.Sandbox.Stop();
  Protobot.PartsManager.DestroyLoadedObjects();
  var data = Protobot.Builds.BuildFile.Read(@"C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Sample Builds/6 Motor Drive (3.25 omni, 360 rpm).pbb");
  Protobot.Builds.SceneBuild.GenerateBuild(data);
  return "parts " + data.parts.Length;
}
var gear = Pick("GEAR-High Strength-60T", -1f, -5f);
if (gear == null) return "no gear";
var rotors = Protobot.Motion.GearTrain.Rotors();
Protobot.Motion.Rotor mine = null;
foreach (var r in rotors) if (r.parts.Contains(gear)) mine = r;
if (f[0] == "cut") {
  // next gear in the line: nearest other spur gear
  GameObject next = null; var nd = 1e9f;
  foreach (var s in all) if (s.gameObject != gear && Protobot.Motion.GearTrain.Teeth(s.gameObject, out _) > 0) { var d = (s.transform.position - gear.transform.position).magnitude; if (d < nd) { nd = d; next = s.gameObject; } }
  var c = gear.GetComponent<Renderer>().bounds.center;
  var axisW = mine != null ? mine.axis : gear.transform.forward;
  var toward = Vector3.ProjectOnPlane(next.GetComponent<Renderer>().bounds.center - c, axisW).normalized;
  var keepW = f.Length > 1 && f[1] == "away" ? -toward : toward;
  var center = mine != null ? mine.start + mine.axis * Vector3.Dot(c - mine.start, mine.axis) : c;
  var off = f.Length > 2 ? float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture) : 0f;
  var pL = gear.transform.InverseTransformPoint(center + keepW * off);
  var nL = gear.transform.InverseTransformDirection(keepW).normalized;
  if (!Protobot.Tools.PartCutting.Cut(gear, pL, nL)) return "cut failed";
  Protobot.Tools.PartCutting.Record(gear.GetComponent<Protobot.SavedObject>(), pL, nL);
  return "cut, kept " + (f.Length > 1 ? f[1] : "toward") + " next " + next.name;
}
if (f[0] == "saw") {
  GameObject next = null; var nd = 1e9f;
  foreach (var s in all) if (s.gameObject != gear && Protobot.Motion.GearTrain.Teeth(s.gameObject, out _) > 0) { var d = (s.transform.position - gear.transform.position).magnitude; if (d < nd) { nd = d; next = s.gameObject; } }
  var c = gear.GetComponent<Renderer>().bounds.center;
  var toward = Vector3.ProjectOnPlane(next.GetComponent<Renderer>().bounds.center - c, mine.axis).normalized;
  var center = mine.start + mine.axis * Vector3.Dot(c - mine.start, mine.axis);
  var off = f.Length > 1 ? float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture) : 0f;
  var saw = UnityEngine.Object.FindAnyObjectByType<Protobot.Tools.PartSaw>(FindObjectsInactive.Include);
  var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
  var T = typeof(Protobot.Tools.PartSaw);
  T.GetField("part", bf).SetValue(saw, gear);
  T.GetField("center", bf).SetValue(saw, center + toward * off);
  T.GetField("normal", bf).SetValue(saw, toward);
  T.GetMethod("ApplyCut", bf).Invoke(saw, null);
  return "sawn";
}
if (f[0] == "pieces") {
  var r2 = "";
  foreach (var s in all) { if (s.id == null || !s.id.StartsWith("GEAR-High Strength-60T") || s.gameObject.layer == 12) continue; var c = s.GetComponent<Renderer>().bounds.center; if (c.x > 0 || Mathf.Abs(c.z + 5) > 2) continue;
    Protobot.Motion.Rotor rr = null; foreach (var r in rotors) if (r.parts.Contains(s.gameObject)) rr = r;
    var sys = rr != null ? Protobot.Motion.GearTrain.SystemOf(rr, rotors) : null;
    r2 += s.name + " holes " + Protobot.Tools.PartDrilling.Holes(s.gameObject).Count + " rotor " + (rr != null) + " sys " + (sys != null ? sys.rotors.Count : -1) + " gears " + (rr != null ? rr.gears.Count : -1) + " | "; }
  return r2;
}
if (f[0] == "info") {
  var holes = Protobot.Tools.PartDrilling.Holes(gear);
  var cur = Protobot.Motion.GearTrain.Current();
  var sys = mine != null ? Protobot.Motion.GearTrain.SystemOf(mine, rotors) : null;
  return "holes " + holes.Count + " rotor " + (mine != null) + " system rotors " + (sys != null ? sys.rotors.Count : -1) + " jammed " + (sys != null && sys.jammed) + " state " + gear.GetComponent<Protobot.SavedObject>().state;
}
if (f[0] == "reload") {
  var data = Protobot.Builds.SceneBuild.ToBuildData();
  Protobot.PartsManager.DestroyLoadedObjects();
  Protobot.Builds.SceneBuild.GenerateBuild(data);
  return "reloaded";
}
return "?";
