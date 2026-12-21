// (Play, a build open) what HeldCheck, DriveCheck and the doubled-parts check find.
var sb = new System.Text.StringBuilder();
var w = System.Diagnostics.Stopwatch.StartNew();
foreach (var p in Protobot.Motion.HeldCheck.Problems()) sb.Append("held: " + p.text + "\n");
sb.Append("(" + w.ElapsedMilliseconds + " ms)\n");
foreach (var p in Protobot.Motion.DriveCheck.Problems()) sb.Append("drive: " + p.text + "\n");
foreach (var h in Protobot.Builds.Interference.Doubles()) sb.Append("double: " + h.copies + " x " + h.a.GetComponent<Protobot.SavedObject>().id + " at " + h.where.ToString("F2") + "\n");
return sb.ToString();
