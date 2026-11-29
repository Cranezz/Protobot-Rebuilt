// (Play) a lone pin or cup lying on its side on the floor, pushed, in the build sandbox. Temp/roll.txt =
//   "make ID"      makes it at (80, r, 80) lying along x (removes the last one)
//   "go V W"       simulates and gives it V in/s along z and W rad/s about its axis (rolling)
//   "read"         its speed, spin and kinetic energy, and where its body's centre of mass is vs its middle
//   "stop"
var cmd = System.IO.File.ReadAllText("Temp/roll.txt").Trim().Split(' ');
System.Func<GameObject> Find = () => UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(p => p.id != null && Protobot.StackPlaceDisplacement.Stacks(p.id) && Vector3.Distance(new Vector3(p.transform.position.x, 0, p.transform.position.z), new Vector3(80, 0, 80)) < 8f).Select(p => p.gameObject).FirstOrDefault();
var ci = System.Globalization.CultureInfo.InvariantCulture;
if (cmd[0] == "make") {
    var old = Find(); if (old != null) UnityEngine.Object.DestroyImmediate(old);
    var made = Protobot.EditorTools.MotionTestRig.Make(cmd[1], new Vector3(80 - 3.24f, 1.6f, 80), Quaternion.Euler(0, 0, -90));
    return "made " + made.name + " box " + made.GetComponentInChildren<Renderer>().bounds.ToString();
}
if (cmd[0] == "stop") { if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "stopped"; }
var part = Find();
if (cmd[0] == "go") {
    if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle();
    var rb = Protobot.Motion.Sandbox.BodyOf(part);
    rb.linearVelocity = new Vector3(0, 0, float.Parse(cmd[1], ci));
    rb.angularVelocity = part.transform.up * float.Parse(cmd[2], ci);
    PlayerPrefs.SetString("t_roll", Time.time.ToString(ci));
    return "pushed";
}
var body = Protobot.Motion.Sandbox.BodyOf(part);
var mid = Protobot.Motion.Sandbox.SimPoint(part, part.GetComponentInChildren<Renderer>().bounds.center);
var ke = 0.5f * body.mass * body.linearVelocity.sqrMagnitude;
var w = Quaternion.Inverse(body.rotation * body.inertiaTensorRotation) * body.angularVelocity;
ke += 0.5f * (body.inertiaTensor.x * w.x * w.x + body.inertiaTensor.y * w.y * w.y + body.inertiaTensor.z * w.z * w.z);
return "t " + (Time.time - float.Parse(PlayerPrefs.GetString("t_roll", "0"), ci)).ToString("0.0") + " v " + body.linearVelocity.magnitude.ToString("0.0") + " w " + body.angularVelocity.magnitude.ToString("0.0") + " KE " + ke.ToString("0.0") + " COM off middle " + (body.worldCenterOfMass - mid).magnitude.ToString("0.00") + " mass " + body.mass.ToString("0.000") + " at " + body.position.ToString("F1");
