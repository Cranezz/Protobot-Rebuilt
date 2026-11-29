var cmd = System.IO.File.ReadAllText("Temp/zipsim.txt").Trim();
if (cmd == "start") { if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "sim"; }
if (cmd == "stop") { if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
System.Func<string, Rigidbody> B = n => Protobot.Motion.Sandbox.BodyOf(GameObject.Find("ZipRig " + n));
System.Func<string, Vector3> P = n => { var g = GameObject.Find("ZipRig " + n); var c = g.GetComponentInChildren<Renderer>().bounds.center; return Protobot.Motion.Sandbox.SimPoint(g, c) - c; };
var o = "standoffs one body " + (B("standoff1") == B("standoff2")) + "; sensor+channel one body " + (B("sensor") == B("channel")) + "; tie limits " + Protobot.Motion.Sandbox.TieLimits.Count + "\n";
foreach (var n in new[] { "channel", "sensor", "standoff1", "standoff2", "cylinder", "shaft" }) o += n + " moved " + P(n).ToString("F2") + "\n";
var cyl = GameObject.Find("ZipRig cylinder"); var ch = GameObject.Find("ZipRig channel");
o += "cylinder to channel now " + Vector3.Distance(Protobot.Motion.Sandbox.SimPoint(cyl, cyl.GetComponentInChildren<Renderer>().bounds.center), Protobot.Motion.Sandbox.SimPoint(ch, ch.GetComponentInChildren<Renderer>().bounds.center)).ToString("F2") + " (built " + Vector3.Distance(cyl.GetComponentInChildren<Renderer>().bounds.center, ch.GetComponentInChildren<Renderer>().bounds.center).ToString("F2") + ")";
return o;
