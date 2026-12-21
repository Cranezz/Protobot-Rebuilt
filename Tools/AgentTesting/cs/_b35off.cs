// (Simulating) switches off the shapes nearest the parts named in Temp/b35off.txt (a part's name, or "Aluminum Part (32)").
var want = System.IO.File.ReadAllText("Temp/b35off.txt").Trim(); var n = 0;
var inst = Protobot.Motion.Sandbox.Instance; var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var root = (Transform)typeof(Protobot.Motion.Sandbox).GetField("root", F).GetValue(inst);
foreach (var c in root.GetComponentsInChildren<Collider>()) { if (c.gameObject.layer != 16) continue; var best = ""; var d = 9e9f; foreach (Transform t in c.transform.parent) { if (t == c.transform || t.GetComponent<MeshRenderer>() == null) continue; var e = (t.position - c.transform.position).magnitude + Quaternion.Angle(t.rotation, c.transform.rotation) * 0.001f; if (e < d) { d = e; best = t.name; } } if (best.Replace("(Clone)", "") == want) { c.enabled = false; n++; } }
return want + ": " + n + " shapes off";
