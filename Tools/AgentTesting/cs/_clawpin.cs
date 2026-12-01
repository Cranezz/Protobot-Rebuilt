// (Play) a pin standing between the claw's fingers (Temp/clawpin.txt "make [DZ]" / "where")
var cmd = System.IO.File.ReadAllText("Temp/clawpin.txt").Trim().Split(' ');
var claw = UnityEngine.Object.FindObjectsByType<Protobot.Motion.ClawMotion>(FindObjectsSortMode.None).First();
if (cmd[0] == "make") {
    var dz = cmd.Length > 1 ? float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture) : 0f;
    var at = claw.transform.TransformPoint(new Vector3(0f, 0f, -2.6f - dz)); at.y = 0f;
    var pin = Protobot.EditorTools.MotionTestRig.Make("OVPN-Red Blue", at, Quaternion.identity);
    var b = pin.GetComponentInChildren<Renderer>().bounds;
    return "pin at " + at.ToString("F2") + " box " + b.min.ToString("F2") + ".." + b.max.ToString("F2") + " claw y " + claw.transform.position.y.ToString("F2");
}
var p = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).First(s => s.id.StartsWith("OVPN"));
var pos = Protobot.Motion.Sandbox.SimPoint(p.gameObject, p.GetComponentInChildren<Renderer>().bounds.center);
var cp = Protobot.Motion.Sandbox.SimPoint(claw.gameObject, claw.transform.position);
return "pin middle " + pos.ToString("F2") + " claw " + cp.ToString("F2");
