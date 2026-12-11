// (Play) Opens the Devices window on the first drive motor (docked while simulating).
var motor = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.MotorDrive>();
if (motor == null) return "no motor";
Protobot.Devices.DevicesPanel.Focus(motor.gameObject, true);
return "ok " + motor.name;
