// Play: for the imported DR4B: (1) each motor's build-mode run (MotorRunner) by 20 degrees: which parts move, by side
// (z < 0 / z > 0); (2) tilt: every rotor part's, bearing's and motor's hole on the shaft's line, its angle to the line.
// -> Temp/dr4bcheck.txt
var sb = new System.Text.StringBuilder();
var all = new System.Collections.Generic.List<UnityEngine.Transform>();
foreach (var pd in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
  if (pd != null && pd.gameObject.activeInHierarchy && pd.transform.position.y > -1000f) all.Add(pd.transform);
sb.AppendLine("parts " + all.Count);
var rotors = Protobot.Motion.GearTrain.Rotors();
foreach (var m in Protobot.Motion.MotorDrive.All) {
  if (m == null) continue;
  var sys = Protobot.Motion.GearTrain.SystemOf(m, rotors);
  if (sys == null) { sb.AppendLine("motor " + m.transform.position.ToString("F2") + " no system"); continue; }
  string why; var run = Protobot.Motion.MotorRunner.Begin(sys, m, out why);
  if (run == null) { sb.AppendLine("motor refused " + why); continue; }
  var pos = new UnityEngine.Vector3[all.Count]; var rot = new UnityEngine.Quaternion[all.Count];
  for (var i = 0; i < all.Count; i++) { pos[i] = all[i].position; rot[i] = all[i].rotation; }
  Protobot.Motion.MotorRunner.Apply(run, 20f);
  sb.AppendLine("motor " + m.transform.position.ToString("F2") + ": run parts " + run.parts.Count + " hanging " + run.hanging.Count);
  int neg = 0, posn = 0;
  for (var i = 0; i < all.Count; i++) {
    var d = (all[i].position - pos[i]).magnitude; var a = UnityEngine.Quaternion.Angle(rot[i], all[i].rotation);
    if (d < 0.01f && a < 0.5f) continue;
    if (pos[i].z < 0) neg++; else posn++;
    sb.AppendLine("   " + all[i].name + " at " + pos[i].ToString("F2") + " moved " + d.ToString("F2") + " turned " + a.ToString("F1"));
  }
  sb.AppendLine("  moved: z<0 " + neg + ", z>0 " + posn);
  Protobot.Motion.MotorRunner.Apply(run, -20f);
  Protobot.Motion.MotorRunner.End(run);
}
// tilt
foreach (var r in rotors) {
  var line = new System.Collections.Generic.List<UnityEngine.GameObject>(r.parts);
  foreach (var b in r.bearings) line.Add(b.part);
  foreach (var mo in r.motors) line.Add(mo.gameObject);
  sb.AppendLine("rotor " + r.Name + " " + r.start.ToString("F2") + " axis " + r.axis.ToString("F3"));
  foreach (var p in line) {
    if (p == null) continue;
    var best = 999f;
    foreach (var h in p.GetComponentsInChildren<Protobot.HoleCollider>()) {
      var f = h.transform.forward; var c = h.transform.position;
      var off = UnityEngine.Vector3.ProjectOnPlane(c - r.start, r.axis).magnitude;
      if (off > 0.3f) continue;
      var ang = UnityEngine.Vector3.Angle(f, r.axis); ang = UnityEngine.Mathf.Min(ang, 180f - ang);
      if (ang < best) best = ang;
    }
    // also the part's own axes against the line (closest)
    var t = p.transform; var axes = new[] { t.right, t.up, t.forward }; var own = 999f;
    foreach (var ax in axes) { var a2 = UnityEngine.Vector3.Angle(ax, r.axis); a2 = UnityEngine.Mathf.Min(a2, 180f - a2); if (a2 < own) own = a2; }
    sb.AppendLine("   " + p.name + " hole " + (best > 900 ? "-" : best.ToString("F2")) + " deg, own axis " + own.ToString("F2") + " deg");
  }
}
System.IO.File.WriteAllText("Temp/dr4bcheck.txt", sb.ToString());
return "ok";
