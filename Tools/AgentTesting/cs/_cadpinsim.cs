// (Play) CAD pivots without screws in the simulation. Temp/cadpinsim.txt: "start" | "read" (each pivot's point as both parts have it now, and how far each part turned) | "stop".
var cmd = System.IO.File.Exists("Temp/cadpinsim.txt") ? System.IO.File.ReadAllText("Temp/cadpinsim.txt").Trim() : "read";
if (cmd == "start") {
    foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(UnityEngine.FindObjectsSortMode.None)) d.Close();
    Protobot.Motion.Sandbox.Stop(); Protobot.Motion.Sandbox.Begin();
    return "running " + Protobot.Motion.Sandbox.Running;
}
if (cmd == "stop") { Protobot.Motion.Sandbox.Stop(); return "stopped"; }
var sb = new System.Text.StringBuilder("running " + Protobot.Motion.Sandbox.Running + "\n");
foreach (var pin in Protobot.CadImport.CadHold.Pins()) {
    var a = pin.Item1; var b = pin.Item2; var point = pin.Item3; var axis = pin.Item4;
    var pa = Protobot.Motion.Sandbox.SimPoint(a, point);
    var pb = Protobot.Motion.Sandbox.SimPoint(b, point);
    var da = Protobot.Motion.Sandbox.SimDirection(a, axis);
    var db = Protobot.Motion.Sandbox.SimDirection(b, axis);
    var ra = Protobot.Motion.Sandbox.SimDirection(a, UnityEngine.Vector3.Cross(axis, UnityEngine.Vector3.up).sqrMagnitude > 0.01f ? UnityEngine.Vector3.Cross(axis, UnityEngine.Vector3.up).normalized : UnityEngine.Vector3.right);
    var rb = Protobot.Motion.Sandbox.SimDirection(b, UnityEngine.Vector3.Cross(axis, UnityEngine.Vector3.up).sqrMagnitude > 0.01f ? UnityEngine.Vector3.Cross(axis, UnityEngine.Vector3.up).normalized : UnityEngine.Vector3.right);
    sb.AppendLine(a.name + " / " + b.name + ": apart " + (pa - pb).magnitude.ToString("0.0000") + "\", axes " + UnityEngine.Vector3.Angle(da, db).ToString("0.00") + " deg, turned apart " + UnityEngine.Vector3.Angle(ra, rb).ToString("0.0") + " deg, at " + pa.ToString("F2"));
}
return sb.ToString();
