// (Play, Simulate just started by _simon.cs) an open chain's lift, up from its bottom then motors off: the stage's speed against the chain's (shaft turn x radius), how far
// the drive shaft is off its axle, each run's slack and pull (lbf), the fastest part.
var S = typeof(Protobot.Motion.Sandbox); var bi = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance; var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
var frames = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor").GetMethod("Frames");
var inst = S.GetField("instance", bf).GetValue(null); var runs = ((System.Collections.IEnumerable)S.GetField("chainRuns", bi).GetValue(inst)).Cast<object>().ToList();
var lifts = Protobot.Motion.MotorDrive.All.Where(m => m != null && Protobot.Motion.Controls.Side(m.gameObject) == "").ToList();
System.Func<Protobot.Motion.MotorDrive, float> W = m => Protobot.Motion.Controls.ForwardKey(m.gameObject) == UnityEngine.InputSystem.Key.J ? -1f : 1f;
System.Func<object, string, object> G = (o, n) => o.GetType().GetField(n, bi).GetValue(o); var lb = 4.448f * (float)S.GetField("Newton", bf).GetRawConstantValue();
var outp = "runs " + runs.Count + " cap " + string.Join(",", runs.Select(r => ((float)G(r, "cap") / lb).ToString("F0"))) + "\n"; var t0 = Time.time;
var rest = runs.Select(r => { var rb = (Rigidbody)G(r, "rotor"); var fr = (Rigidbody)G(G(r, "a"), "frame"); return fr.transform.InverseTransformPoint(rb.position); }).ToList();
var dir = System.IO.File.ReadAllText("Temp/runphys.txt").Trim() == "down" ? 1f : -1f; for (var i = 0; i < 130; i++) { if (i == 5) foreach (var m in lifts) m.Manual = dir * W(m); if (i == 100) foreach (var m in lifts) m.Manual = 0f;
  frames.Invoke(null, new object[] { 2 }); if (i % 6 != 0) continue;
  outp += (Time.time - t0).ToString("F2") + "s"; for (var k = 0; k < runs.Count; k++) { var r = runs[k]; var a = G(r, "a"); var b = G(r, "b"); var rb = (Rigidbody)G(r, "rotor"); var st = (Rigidbody)G(r, "body"); var fr = (Rigidbody)G(a, "frame"); var rad = (float)G(a, "spoolRadius"); var j = (ConfigurableJoint)G(r, "joint");
    outp += " | stage v " + (st.linearVelocity.y - fr.linearVelocity.y).ToString("F1") + " chain v " + ((rb.angularVelocity - fr.angularVelocity).magnitude * rad).ToString("F1") + " off " + (fr.transform.InverseTransformPoint(rb.position) - rest[k]).magnitude.ToString("F3") + " slack " + ((float)G(a, "slack")).ToString("F3") + "/" + ((float)G(b, "slack")).ToString("F3") + " F " + ((float)G(r, "force") / lb).ToString("F0") + " t " + ((float)G(a, "tension")).ToString("F0") + "/" + ((float)G(b, "tension")).ToString("F0"); }
  outp += " fast " + UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(q => q.gameObject.layer == 16).Max(q => q.linearVelocity.magnitude).ToString("F0") + "\n"; }
UnityEditor.EditorApplication.isPaused = false; Protobot.Motion.Sandbox.Toggle(); return outp;
