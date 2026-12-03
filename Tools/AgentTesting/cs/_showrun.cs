// Play: turns every named motor's system 90 degrees and back with MotorRunner (as a run in build mode), reporting errors
// and what moved (the biggest part move, inches / degrees). -> Temp/showrun.txt
var sb = new System.Text.StringBuilder();
foreach (var m in UnityEngine.Object.FindObjectsByType<Protobot.Motion.MotorDrive>(UnityEngine.FindObjectsSortMode.None)) {
  var name = Protobot.Motion.Controls.GivenName(m.gameObject);
  try {
    var sys = Protobot.Motion.GearTrain.SystemOf(m);
    if (sys == null) { sb.AppendLine(name + ": no system"); continue; }
    string why; var run = Protobot.Motion.MotorRunner.Begin(sys, m, out why);
    if (run == null) { sb.AppendLine(name + ": refused " + why); continue; }
    var parts = new System.Collections.Generic.List<UnityEngine.Transform>();
    foreach (var r in sys.rotors) foreach (var p in r.parts) if (p != null) parts.Add(p.transform);
    foreach (var s in sys.sliders) if (s.part != null) parts.Add(s.part.transform);
    var pos = new System.Collections.Generic.List<UnityEngine.Vector3>(); var rot = new System.Collections.Generic.List<UnityEngine.Quaternion>();
    foreach (var t in parts) { pos.Add(t.position); rot.Add(t.rotation); }
    Protobot.Motion.MotorRunner.Apply(run, 90f);
    float mv = 0f, tn = 0f; for (var i = 0; i < parts.Count; i++) { mv = UnityEngine.Mathf.Max(mv, (parts[i].position - pos[i]).magnitude); tn = UnityEngine.Mathf.Max(tn, UnityEngine.Quaternion.Angle(rot[i], parts[i].rotation)); }
    var slide = 0f; foreach (var s in sys.sliders) if (s.part != null) slide = UnityEngine.Mathf.Max(slide, (s.part.transform.position - pos[parts.IndexOf(s.part.transform)]).magnitude);
    Protobot.Motion.MotorRunner.Apply(run, -90f);
    float back = 0f; for (var i = 0; i < parts.Count; i++) back = UnityEngine.Mathf.Max(back, (parts[i].position - pos[i]).magnitude);
    Protobot.Motion.MotorRunner.End(run);
    sb.AppendLine(name + ": parts " + parts.Count + " turned up to " + tn.ToString("0") + " deg, moved " + mv.ToString("0.00") + "\" (sliders " + slide.ToString("0.000") + "\"), back within " + back.ToString("0.000") + "\"");
  } catch (System.Exception e) { sb.AppendLine(name + ": ERROR " + e.GetType().Name + " " + e.Message); }
}
System.IO.File.WriteAllText("Temp/showrun.txt", sb.ToString());
return "ok";
