Protobot.Motion.Sandbox.TestSticks = () => (new Vector2(1f, 0f), Vector2.zero);
Protobot.Motion.Sandbox.Begin();
var sb = new System.Text.StringBuilder("sim " + Protobot.Motion.Sandbox.Running + " strafes " + Protobot.Motion.Sandbox.Strafes + " layout:");
foreach (var r in Protobot.Motion.Controls.DriveLayout(Protobot.Motion.Controls.Drive)) sb.Append(" [" + r.Item1 + " " + r.Item2 + "]");
return sb.ToString();
