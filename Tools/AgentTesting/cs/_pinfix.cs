// (Play, a game running) Temp/pinfix.txt: "offset X" contact offset on game pieces' (18) and the robot's (16) colliders; "iter N V" pieces' solver iterations
var a = System.IO.File.ReadAllText("Temp/pinfix.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture; int n = 0;
if (a[0] == "offset") { var x = float.Parse(a[1], inv); foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) if (c.gameObject.layer == 16 || c.gameObject.layer == 18) { c.contactOffset = x; n++; } return "offset " + x + " on " + n; }
if (a[0] == "iter") { foreach (var r in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (r.gameObject.layer == 18) { r.solverIterations = int.Parse(a[1]); r.solverVelocityIterations = int.Parse(a[2]); n++; } return "iter on " + n; }
if (a[0] == "ccd") { foreach (var r in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (r.gameObject.layer == 16 && !r.isKinematic) { r.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; n++; } return "ccd on " + n; }
return "?";
