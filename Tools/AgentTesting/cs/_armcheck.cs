var claw = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.id == "VXMOTIONPARTS-V5 Claw").Select(s => s.gameObject).FirstOrDefault();
var p = claw.transform.position;
if (Protobot.Motion.Sandbox.Running) p = Protobot.Motion.Sandbox.SimPoint(claw, p);
var arm = Protobot.Motion.MotorDrive.All.FirstOrDefault(m => m != null && Protobot.Motion.Controls.GivenName(m.gameObject) == "Arm");
var sys = arm != null ? Protobot.Motion.GearTrain.SystemOf(arm) : null;
return "claw at " + p.ToString("F2") + "; arm system: " + (sys == null ? "none" : sys.rotors.Count + " rotors" + (sys.jammed ? " JAMMED (" + sys.jamReason + ")" : "") + ", rotor parts " + string.Join(";", sys.rotors.Select(r => string.Join(",", r.parts.Select(q => q.name.Replace("(Clone)",""))))));
