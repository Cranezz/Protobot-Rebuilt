// set a Sandbox static field: Temp/setstatic.txt "Name value"
var a = System.IO.File.ReadAllText("Temp/setstatic.txt").Trim().Split(' ');
var f = typeof(Protobot.Motion.Sandbox).GetField(a[0], System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
if (f.FieldType == typeof(bool)) f.SetValue(null, bool.Parse(a[1])); else f.SetValue(null, float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture));
return a[0] + " = " + f.GetValue(null);
