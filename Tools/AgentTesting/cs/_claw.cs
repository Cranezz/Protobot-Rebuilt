// (Play) the claw: Temp/claw.txt = "info" | "set DEG" | "open" | "close" | "sim"
var cmd = System.IO.File.ReadAllText("Temp/claw.txt").Trim().Split(' ');
var claw = UnityEngine.Object.FindObjectsByType<Protobot.Motion.ClawMotion>(FindObjectsSortMode.None).FirstOrDefault();
if (claw == null) return "no claw";
if (cmd[0] == "set") claw.SetInstant(float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture));
if (cmd[0] == "open") claw.OpenOrClose(true);
if (cmd[0] == "close") claw.OpenOrClose(false);
var m = claw.Driver();
var s = "enabled " + claw.enabled + " opening " + claw.Opening.ToString("F1") + " closed " + claw.Closed.ToString("F1") + " gap " + claw.GapAt(claw.Opening).ToString("F2") + "\" (open " + claw.GapAt(Protobot.Motion.ClawMotion.MostOpen).ToString("F2") + "\") driver " + (m == null ? "none" : Protobot.Motion.Controls.GivenName(m.gameObject) + " per deg " + claw.OpeningPerMotorDegree(m).ToString("F3")) + " token " + Protobot.Motion.Dynamics.Token(claw.gameObject, "claw");
s += " | pieces " + string.Join(", ", claw.Pieces.Select(p => p.name + " " + p.localPosition.ToString("F2")));
foreach (var c in Protobot.Motion.Sandbox.SimClaws()) s += " | sim target " + c.target.ToString("F1") + " shown " + c.shown.ToString("F1");
return s;
