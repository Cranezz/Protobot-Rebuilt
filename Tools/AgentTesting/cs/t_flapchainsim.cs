// (sandbox running) "motors P": every motor at P; "read": chain flap bodies, layers, how far each moved since the last read
var a = System.IO.File.ReadAllText("Temp/flapcs.txt").Trim().Split(' ');
if (a[0] == "motors") { foreach (var m in Protobot.Motion.MotorDrive.Live()) m.Manual = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); return "motors on"; }
var bodies = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.name == "Chain flap").OrderBy(r => r.GetInstanceID()).ToList();
var before = PlayerPrefs.GetString("t_flapcs", "");
var now = string.Join(";", bodies.Select(r => r.position.x.ToString("F3") + "," + r.position.y.ToString("F3") + "," + r.position.z.ToString("F3")));
PlayerPrefs.SetString("t_flapcs", now);
var moved = 0; var most = 0f;
var b = before.Split(';');
for (var i = 0; i < bodies.Count && i < b.Length; i++) { var f = b[i].Split(','); if (f.Length < 3) continue; var p = new Vector3(float.Parse(f[0]), float.Parse(f[1]), float.Parse(f[2])); var d = (bodies[i].position - p).magnitude; if (d > 0.05f) moved++; most = Mathf.Max(most, d); }
var pieces = bodies.Sum(r => r.GetComponentsInChildren<BoxCollider>().Length);
var layers = string.Join(",", bodies.SelectMany(r => r.GetComponentsInChildren<BoxCollider>()).Select(c => c.gameObject.layer).Distinct());
var shown = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Count(r => r.name == "Flap" && r.enabled && r.transform.root.name == "Simulation");
return "chain flap bodies " + bodies.Count + " (kinematic " + bodies.Count(r => r.isKinematic) + ") pieces " + pieces + " layers " + layers + "; shown flap copies " + shown + "; moved " + moved + " most " + most.ToString("F2") + "\"";
