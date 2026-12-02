// (Play) The interference check (build 128) on what's open: pairs found, the time it took. Temp/interfere.txt "open" opens
// the dialog too.
var sw = System.Diagnostics.Stopwatch.StartNew();
var hits = Protobot.Builds.Interference.Check();
var sb = new System.Text.StringBuilder(hits.Count + " overlapping pairs in " + sw.ElapsedMilliseconds + " ms\n");
var n = 0;
foreach (var h in hits) { if (++n > 25) break; sb.AppendLine(h.a.name + " #" + h.a.GetInstanceID() + " & " + h.b.name + " #" + h.b.GetInstanceID() + " depth " + h.depth.ToString("F3") + " pts " + h.points + " at " + h.where.ToString("F2")); }
if (System.IO.File.Exists("Temp/interfere.txt") && System.IO.File.ReadAllText("Temp/interfere.txt").Contains("open")) Protobot.Interface.InterferencePanel.Open();
return sb.ToString();
