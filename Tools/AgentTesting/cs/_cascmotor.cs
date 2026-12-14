// (tests) points t_casc_run.cs at the rigged cascade's winch motor (the motor whose shaft carries the winch drum)
var drum = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).FirstOrDefault(o => o.id != null && o.id.Contains("Winch Drum"));
var motors = Protobot.Motion.MotorDrive.All.Where(m => m != null).OrderBy(m => drum != null ? Vector3.Distance(m.transform.position, drum.transform.position) : 0f).ToList();
var motor = motors.First();
PlayerPrefs.SetInt("t_casc_motor", Protobot.Builds.Timeline.IdOf(motor.GetComponent<Protobot.SavedObject>()));
return "motor " + motor.name + " at " + motor.transform.position.ToString("F2") + " uid " + PlayerPrefs.GetInt("t_casc_motor");
