var hinge = UnityEngine.Object.FindObjectsByType<Protobot.Motion.HingePart>(FindObjectsSortMode.None).FirstOrDefault();
var a = float.Parse(System.IO.File.ReadAllText("Temp/hingeangle.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
if (!hinge.BeginManual()) return "refused";
hinge.ManualTo(a); hinge.EndManual();
return "angle " + hinge.Angle;
