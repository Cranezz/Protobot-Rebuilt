var all = new System.Collections.Generic.List<UnityEngine.GameObject>();
UnityEngine.GameObject motor = null;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    all.Add(s.gameObject);
    if (s.id != null && s.id.StartsWith("MOTR") && motor == null) motor = s.gameObject;
}
var drive = motor.GetComponent<Protobot.Motion.MotorDrive>();
var inChildren = motor.GetComponentInChildren<Protobot.Motion.MotorDrive>();
var axles = 0; foreach (var g in all) if (g != motor && g.GetComponent<Protobot.ConnectingPart>() != null) axles++;
var before = motor.transform.rotation.eulerAngles;
var moved = Protobot.CadImport.Fastening.AimSocket(motor, all);
return "drive " + (drive != null) + " inChildren " + (inChildren != null) + " axles " + axles + " moved " + moved + " " + before.ToString("F0") + " -> " + motor.transform.rotation.eulerAngles.ToString("F0");
