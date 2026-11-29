var v = float.Parse(System.IO.File.ReadAllText("Temp/flapcut.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
var n = 0;
foreach (var t in Protobot.Motion.ZipTie.All) if (t.tail > 0.01f || v > 0f) { if (t.posts.Count == 1) { t.Change(t.kind, 0f, v); n++; } }
return "changed " + n + " to tail " + v;
