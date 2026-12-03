// Play: each motor's drive system in the build (named motors): rotors, the parts that turn, jams, a run's refusal.
// -> Temp/showcheck.txt
var sb = new System.Text.StringBuilder();
var all = Protobot.Motion.GearTrain.Rotors();
foreach (var m in UnityEngine.Object.FindObjectsByType<Protobot.Motion.MotorDrive>(UnityEngine.FindObjectsSortMode.None)) {
  var name = Protobot.Motion.Controls.GivenName(m.gameObject);
  var sys = Protobot.Motion.GearTrain.SystemOf(m, all);
  if (sys == null) { sb.AppendLine(name + ": NO SHAFT"); continue; }
  var parts = new System.Collections.Generic.List<string>();
  foreach (var r in sys.rotors) foreach (var p in r.parts) { var so = p.GetComponent<Protobot.SavedObject>(); if (so != null && !so.id.StartsWith("SHFT") && !so.id.StartsWith("MOTR")) parts.Add(so.id + "x" + sys.ratio[r].ToString("0.##")); }
  string why = null;
  var run = Protobot.Motion.MotorRunner.Begin(sys, m, out why);
  if (run != null) Protobot.Motion.MotorRunner.End(run);
  sb.AppendLine(name + ": rotors " + sys.rotors.Count + " chains " + sys.chains.Count + " sliders " + sys.sliders.Count + " diffs " + sys.differentials.Count + (sys.jammed ? " JAMMED " + sys.jamReason : "") + (run == null ? " REFUSED " + why : "") + " | " + string.Join(", ", parts));
}
System.IO.File.WriteAllText("Temp/showcheck.txt", sb.ToString());
return sb.Length + " chars";
