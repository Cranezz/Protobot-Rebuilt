var h = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.HingePart>();
var deg = float.Parse(System.IO.File.ReadAllText("Temp/hingeat.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
h.BeginManual(); h.ManualTo(deg); h.EndManual();
return "angle " + h.Angle.ToString("0.0") + " pin " + h.PinPoint.ToString("0.00") + " axis " + h.PinAxis.ToString("0.00");
