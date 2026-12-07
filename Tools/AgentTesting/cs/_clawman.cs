// (Play) Temp/clawman.txt: power (-1..1) for every claw's driving motor
var p = float.Parse(System.IO.File.ReadAllText("Temp/clawman.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
var s = "";
foreach (var c in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ClawMotion>(FindObjectsSortMode.None)) {
    var m = c.Driver();
    if (m != null) { m.Manual = p; s += m.name + " "; }
}
return "claw motors: " + s;
