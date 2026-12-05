// (Play, simulating) camera from the robot's right side on the claw's body's middle
var claw = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).First(s => s.id == "VXMOTIONPARTS-V5 Claw").gameObject;
var at = Protobot.Motion.Sandbox.Running ? Protobot.Motion.Sandbox.SimPoint(claw, claw.transform.position) : claw.transform.position;
Protobot.Motion.Sandbox.Instance?.SetCamera(Protobot.Motion.Sandbox.CameraMode.Free);
Protobot.PivotCamera.Main.SetTransform(at + new Vector3(0f, 3f, -7f), new Vector3(10f, -90f, 0f), -34f);
return "side at " + at.ToString("F1");
