var m = Protobot.Motion.MotorDrive.Live().First(x => Protobot.Motion.Controls.GivenName(x.gameObject) == "Claw");
var screws = Protobot.GroupManager.Neighbours(m.gameObject).ToList();
m.gameObject.SetActive(false);
foreach (var s in screws) if (s.GetComponent<Protobot.Screw>() != null) s.SetActive(false);
return "claw motor off with " + screws.Count + " neighbours";
