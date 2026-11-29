// (Play) Temp/stack.txt = "SEQ" of letters P (pin) / C (cup) / c (cup flipped): makes the first piece standing on the
// grid at (60, 0, 60), then each next one where StackPlaceDisplacement puts it when held over the last (mouse at its
// top), and prints each piece's bottom and top heights and the step from the one before. "clear" removes them.
var seq = System.IO.File.ReadAllText("Temp/stack.txt").Trim();
var o = new System.Text.StringBuilder();
if (seq == "clear") {
    foreach (var p in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None))
        if (p.id != null && Protobot.StackPlaceDisplacement.Stacks(p.id) && Vector3.Distance(p.transform.position, new Vector3(60, p.transform.position.y, 60)) < 3f) UnityEngine.Object.Destroy(p.gameObject);
    return "cleared";
}
GameObject last = null;
foreach (var ch in seq) {
    var id = ch == 'P' ? "OVPN-Red Blue" : "OVCP";
    var turn = ch == 'c' ? Quaternion.Euler(180, 0, 0) : Quaternion.identity;
    GameObject made;
    if (last == null) {
        made = Protobot.EditorTools.MotionTestRig.Make(id, new Vector3(60, ch == 'c' ? 6.5f : 0f, 60), turn);
    } else {
        var mesh = Protobot.PartsManager.GetPartType(id.Split('-')[0]).GetComponent<Protobot.PartGenerator>();
        made = Protobot.EditorTools.MotionTestRig.Make(id, new Vector3(0, -100, 0), turn);
        var m = made.GetComponent<MeshFilter>().sharedMesh;
        var top = last.GetComponentInChildren<Renderer>().bounds.max;
        Protobot.Transformations.Displacement d;
        if (!Protobot.StackPlaceDisplacement.For(m, turn, last, top, made, out d)) return o + "no stack for " + ch;
        made.transform.SetPositionAndRotation(d.translation.Position, d.rotation.Orientation);
    }
    Physics.SyncTransforms();
    var b = made.GetComponentInChildren<Renderer>().bounds;
    o.Append(ch + " bottom " + b.min.y.ToString("0.00") + " top " + b.max.y.ToString("0.00") + (last != null ? " step " + (b.center.y - last.GetComponentInChildren<Renderer>().bounds.center.y).ToString("0.00") + " x " + (b.center.x - 60).ToString("0.00") + " z " + (b.center.z - 60).ToString("0.00") : "") + "\n");
    last = made;
}
return o.ToString();
