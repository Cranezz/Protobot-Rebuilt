var s = "";
foreach (var m in Protobot.Motion.MotorDrive.Live()) s += "uid " + m.GetComponent<Protobot.SavedObject>().uid + " side '" + Protobot.Motion.Controls.Side(m.gameObject) + "' state '" + m.GetComponent<Protobot.SavedObject>().state + "' at " + m.transform.position.ToString("F1") + "\n";
return s;
