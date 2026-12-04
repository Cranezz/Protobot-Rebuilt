var sb = new System.Text.StringBuilder();
foreach (var m in Protobot.Motion.MotorDrive.Live()) sb.Append(m.transform.position.ToString("F1") + " side " + Protobot.Motion.Controls.Side(m.gameObject) + " rev " + Protobot.Motion.Controls.Reversed(m.gameObject) + " keys " + Protobot.Motion.Controls.ForwardKey(m.gameObject) + "/" + Protobot.Motion.Controls.ReverseKey(m.gameObject) + " " + Protobot.Motion.Controls.Stopping(m.gameObject) + "; ");
return sb.ToString();
