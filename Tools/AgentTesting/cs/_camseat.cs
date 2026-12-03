// Play: a cam rig at (40,20,0): 3" shaft along Z, the VEX Drop Off Cam on it, the Cam Follower Mounting Bracket over it
// (slot along Y), the follower seated by FollowerPlaceDisplacement.Seat; then the gear kit's slider and a turn.
// Temp/camseat.txt: "build" or "run" (turn the cam 360 in 30s and print the follower's height).
var sb = new System.Text.StringBuilder();
var cmd = System.IO.File.Exists("Temp/camseat.txt") ? System.IO.File.ReadAllText("Temp/camseat.txt").Trim() : "build";
var C = new UnityEngine.Vector3(40f, 20f, 0f);
var X = UnityEngine.Vector3.right; var Y = UnityEngine.Vector3.up; var Z = UnityEngine.Vector3.forward;
if (cmd == "build") {
  foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) if (s.transform.position.x > 35f && s.transform.position.x < 50f) UnityEngine.Object.Destroy(s.gameObject);
  var shaft = Protobot.PartsManager.GeneratePart("SHFT-Normal-3", C, UnityEngine.Quaternion.LookRotation(Z));
  var cam = Protobot.PartsManager.GeneratePart("VXADVANCEDGEARS-Drop Off Cam", C, UnityEngine.Quaternion.identity);
  var sh = Protobot.Motion.GearKit.Measure(cam);
  var rot = UnityEngine.Quaternion.FromToRotation(sh.axis, Z);
  cam.transform.SetPositionAndRotation(C - rot * sh.center, rot);
  var maxR = 0f; foreach (var v in cam.GetComponent<UnityEngine.MeshFilter>().sharedMesh.vertices) { var w = cam.transform.TransformPoint(v) - C; w.z = 0; maxR = UnityEngine.Mathf.Max(maxR, w.magnitude); }
  var br = Protobot.PartsManager.GeneratePart("VXADVANCEDGEARS-Cam Follower Mounting Bracket", C, UnityEngine.Quaternion.identity);
  br.transform.rotation = UnityEngine.Quaternion.LookRotation(Y, -Z);   // its slot (local z) along Y
  UnityEngine.Vector3 sc, sa; Protobot.FollowerPlaceDisplacement.Window(br, out sc, out sa);
  br.transform.position += (C + Y * (maxR + 1.2f)) - sc;
  Protobot.FollowerPlaceDisplacement.Window(br, out sc, out sa);
  sb.AppendLine("cam max r " + maxR.ToString("0.000") + " slot " + sc.ToString("0.000") + " along " + sa.ToString("0.00"));
  var fol = Protobot.PartsManager.GeneratePart("VXADVANCEDGEARS-Cam Follower", C + Y * 6f, UnityEngine.Quaternion.identity);
  var mesh = fol.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
  UnityEngine.Vector3 p; UnityEngine.Quaternion q;
  var ok = Protobot.FollowerPlaceDisplacement.Seat(mesh, br, UnityEngine.Quaternion.identity, C, out p, out q);
  fol.transform.SetPositionAndRotation(p, q);
  var lo = 1e9f; var hiT = -1e9f; foreach (var v in mesh.vertices) { var w = fol.transform.TransformPoint(v); lo = UnityEngine.Mathf.Min(lo, w.y); hiT = UnityEngine.Mathf.Max(hiT, w.y); }
  sb.AppendLine("seat " + ok + " pos " + p.ToString("0.000") + " along " + (q * Z).ToString("0.00") + " follower y " + (lo - C.y).ToString("0.000") + ".." + (hiT - C.y).ToString("0.000") + " (cam top " + maxR.ToString("0.00") + ")");
  // a plate the bracket is on, so the follower's frame is grounded
  return sb.ToString();
}
var rotors = Protobot.Motion.GearTrain.Rotors();
Protobot.Motion.Rotor best = null; var bd = 1e9f;
foreach (var r in rotors) { var d = (r.shaft.GetComponent<UnityEngine.Renderer>().bounds.center - C).magnitude; if (d < bd) { bd = d; best = r; } }
if (best == null || bd > 2f) return "no rotor near";
var sys = Protobot.Motion.GearTrain.SystemOf(best, rotors);
sb.AppendLine("sliders " + sys.sliders.Count);
if (sys.sliders.Count == 0) return sb.ToString();
var sl = sys.sliders[0];
string why; var run = Protobot.Motion.MotorRunner.Begin(sys, null, out why);
var y0 = sl.part.transform.position.y;
for (var a = 0; a <= 360; a += 30) { sb.Append(a + ":" + (sl.part.transform.position.y - y0).ToString("0.00") + " | "); Protobot.Motion.MotorRunner.Apply(run, 30f); }
Protobot.Motion.MotorRunner.End(run);
return sb.ToString();
