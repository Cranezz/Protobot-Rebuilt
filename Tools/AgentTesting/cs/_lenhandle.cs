// (Play) Temp/lenhandle.txt: "sel" (select the first CCHL), "grab SIDE" (start dragging the +1/-1 end, button down),
// "move HOLES" (mouse to HOLES holes out along the dragged line), "let" (button up), "state", "undo".
var c = System.IO.File.ReadAllText("Temp/lenhandle.txt").Trim().Split(' ');
var h = UnityEngine.Object.FindAnyObjectByType<Protobot.Tools.LengthHandles>();
var ty = typeof(Protobot.Tools.LengthHandles);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var mouse = UnityEngine.InputSystem.Mouse.current;
var sel = Protobot.Tools.SelectTool.SelectedPart;
if (c[0] == "sel") {
    GameObject part = null; string t, s; int n;
    foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy && Protobot.Tools.PartLength.CanChange(p, out t, out s, out n) && p.GetComponent<Protobot.SavedObject>().id.StartsWith(c.Length > 1 ? c[1] : "CCHL")) { if (part == null || p.GetComponent<Renderer>().bounds.max.y > part.GetComponent<Renderer>().bounds.max.y) part = p; }
    Protobot.Tools.PartLength.Edit(part, part.transform.position);
    Protobot.PivotCamera.Main.MoveFocusPosition(part.transform.position);
    return "selected " + part.GetComponent<Protobot.SavedObject>().id + " at " + part.transform.position.ToString("F3") + " right " + part.transform.right.ToString("F2");
}
if (c[0] == "grab") {
    int side = int.Parse(c[1]); string t, s; int n;
    Protobot.Tools.PartLength.CanChange(sel, out t, out s, out n);
    var box = ((Bounds)typeof(Protobot.Tools.PartLength).GetMethod("LocalBox", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { sel }));
    var end = sel.transform.TransformPoint(new Vector3(side > 0 ? box.max.x : box.min.x, box.center.y, box.center.z));
    ty.GetField("dragging", bf).SetValue(h, sel); ty.GetField("dragSide", bf).SetValue(h, side);
    ty.GetField("count", bf).SetValue(h, n); ty.GetField("holes", bf).SetValue(h, n);
    ty.GetField("lineStart", bf).SetValue(h, end); ty.GetField("lineDirection", bf).SetValue(h, sel.transform.right * side);
    var sp = Camera.main.WorldToScreenPoint(end);
    UnityEngine.InputSystem.LowLevel.InputState.Change(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = new Vector2(sp.x, sp.y) }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true));
    return "grabbed end " + end.ToString("F3") + " holes " + n;
}
if (c[0] == "move" || c[0] == "let") {
    var start = (Vector3)ty.GetField("lineStart", bf).GetValue(h); var dir = (Vector3)ty.GetField("lineDirection", bf).GetValue(h);
    var to = c[0] == "move" ? start + dir * (float.Parse(c[1]) * 0.5f) : (Vector3)Camera.main.ScreenToWorldPoint(new Vector3(mouse.position.ReadValue().x, mouse.position.ReadValue().y, 10f));
    var pos = c[0] == "move" ? (Vector2)Camera.main.WorldToScreenPoint(to) : mouse.position.ReadValue();
    UnityEngine.InputSystem.LowLevel.InputState.Change(mouse, new UnityEngine.InputSystem.LowLevel.MouseState { position = pos }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, c[0] == "move"));
    return "mouse " + pos;
}
if (c[0] == "undo") { UnityEngine.Object.FindAnyObjectByType<Protobot.StateSystems.StateSystem>().Undo(); return "undone"; }
var d = ty.GetField("dragging", bf).GetValue(h);
string tt, ss; int nn = 0;
var info = sel == null ? "nothing selected" : sel.GetComponent<Protobot.SavedObject>().id + " at " + sel.transform.position.ToString("F3");
if (sel != null) { var b = ((Bounds)typeof(Protobot.Tools.PartLength).GetMethod("LocalBox", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { sel })); info += " ends " + sel.transform.TransformPoint(new Vector3(b.min.x, 0, 0)).ToString("F3") + " " + sel.transform.TransformPoint(new Vector3(b.max.x, 0, 0)).ToString("F3"); }
return info + " | dragging " + (d != null) + " holes " + ty.GetField("holes", bf).GetValue(h) + " busy " + Protobot.Tools.LengthHandles.Busy;
