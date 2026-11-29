// (Play) the real placing path: Temp/stackplace.txt =
//   "hold ID"    starts placing that part as the parts list does
//   "point UID|PIECE N"  points the mouse at the side of a part (by uid) or the Nth piece of the t_stack tower (from the bottom)
//   "read"       where the held part's ghost is and how it's turned
//   "place"      places it
var cmd = System.IO.File.ReadAllText("Temp/stackplace.txt").Trim().Split(' ');
var pl = Protobot.Placement.Instance;
if (cmd[0] == "hold") {
    var type = Protobot.PartsManager.GetPartType(cmd[1].Split('-')[0]);
    var gen = type.GetComponent<Protobot.PartGenerator>();
    Protobot.PartsManager.SetParams(gen, cmd[1]);
    if (Protobot.Placement.IsPlacing) pl.StopPlacing();
    pl.StartPlacing(new Protobot.PartPlacementData(gen, type, pl.transform));
    return "holding " + cmd[1];
}
if (cmd[0] == "point") {
    var tower = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)
        .Where(p => p.id != null && Protobot.StackPlaceDisplacement.Stacks(p.id) && Mathf.Abs(p.transform.position.x - 60) < 2 && Mathf.Abs(p.transform.position.z - 60) < 2)
        .OrderBy(p => p.GetComponentInChildren<Renderer>().bounds.center.y).ToList();
    var target = tower[int.Parse(cmd[1])].gameObject;
    var b = target.GetComponentInChildren<Renderer>().bounds;
    var cam = Camera.main;
    // the side of the piece facing the camera, at its middle
    var toward = cam.transform.position - b.center; toward.y = 0; toward.Normalize();
    var p3 = b.center + toward * b.extents.x * 0.9f;
    var s = cam.WorldToScreenPoint(p3);
    UnityEngine.InputSystem.LowLevel.InputState.Change(UnityEngine.InputSystem.Mouse.current.position, new Vector2(s.x, s.y));
    return "pointing at piece " + cmd[1] + " (" + target.name + ") screen " + s.ToString("F0");
}
if (cmd[0] == "read") return "placing " + Protobot.Placement.IsPlacing + " ghost at " + pl.transform.position.ToString("F2") + " up " + pl.transform.up.ToString("F2");
if (cmd[0] == "place") { typeof(Protobot.Placement).GetMethod("Place", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Invoke(pl, null); return "placed"; }
return "?";
