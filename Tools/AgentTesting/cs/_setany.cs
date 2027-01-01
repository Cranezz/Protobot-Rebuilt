// Temp/flags219.txt: "Name=value ...": sets Sandbox's static test switches, bool (0/1) or float
var T = typeof(Protobot.Motion.Sandbox); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static; var s = "";
foreach (var w in System.IO.File.ReadAllText("Temp/flags219.txt").Trim().Split(' ')) { var p = w.Split('='); var f = T.GetField(p[0], F); if (f == null || f.IsLiteral) { s += "no " + p[0] + " "; continue; } var v = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture); f.SetValue(null, f.FieldType == typeof(bool) ? (object)(v != 0f) : (object)v); s += p[0] + "=" + f.GetValue(null) + " "; }
return s;
