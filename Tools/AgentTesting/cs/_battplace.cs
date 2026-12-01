// (Play) placing a battery into a lone clip through the real Placement: Temp/battplace.txt = "clip" | "hold" | "point" | "read" | "place" | "check"
var cmd = System.IO.File.ReadAllText("Temp/battplace.txt").Trim();
var pl = Protobot.Placement.Instance;
System.Func<GameObject> Clip = () => UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.id == "BTCL").Select(s => s.gameObject).FirstOrDefault(g => g.transform.position.x > 20f);
if (cmd == "clip") {
    var c = Protobot.EditorTools.MotionTestRig.Make("BTCL", new Vector3(30f, 0.355f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.right));
    return "clip at " + c.transform.position.ToString("F2");
}
if (cmd == "hold") {
    var type = Protobot.PartsManager.GetPartType("BTRY");
    var gen = type.GetComponent<Protobot.PartGenerator>();
    if (Protobot.Placement.IsPlacing) pl.StopPlacing();
    pl.StartPlacing(new Protobot.PartPlacementData(gen, type, pl.transform));
    return "holding BTRY";
}
if (cmd == "point") {
    var c = Clip();
    var p3 = c.transform.TransformPoint(new Vector3(0.6f, 0.1f, -0.25f));
    var cam = Camera.main;
    cam.transform.position = p3 + new Vector3(0f, 8f, -6f);
    cam.transform.LookAt(p3);
    var s = cam.WorldToScreenPoint(p3);
    UnityEngine.InputSystem.LowLevel.InputState.Change(UnityEngine.InputSystem.Mouse.current.position, new Vector2(s.x, s.y));
    return "pointing at " + p3.ToString("F2") + " screen " + s.ToString("F0");
}
if (cmd == "read") return "placing " + Protobot.Placement.IsPlacing + " ghost at " + pl.transform.position.ToString("F2") + " rot " + pl.transform.eulerAngles.ToString("F0");
if (cmd == "place") { typeof(Protobot.Placement).GetMethod("Place", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Invoke(pl, null); return "placed"; }
var b = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.id == "BTRY").Select(s => s.gameObject).FirstOrDefault(g => g.transform.position.x > 20f);
if (b == null) return "no battery placed";
var hold = b.GetComponent<Protobot.Motion.BatteryHold>(); hold.Check();
var r = b.GetComponent<Renderer>().bounds;
return "battery " + r.min.ToString("F2") + ".." + r.max.ToString("F2") + " held by " + hold.Clips.Count + " clip top " + Clip().GetComponent<Renderer>().bounds.max.y.ToString("F2");
