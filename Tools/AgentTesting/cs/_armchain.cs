// (Play, after t_tens "build" + "finish") #47: a second chain wholly on the swinging arm: two 10T sprockets on shafts through its
// flanges, a chain round them, a zip tie from the chain to the arm. Temp/armchain.txt: "parts" | "chain" | "tie"
var cmd = System.IO.File.ReadAllText("Temp/armchain.txt").Trim();
var rig = System.Type.GetType("Protobot.EditorTools.MotionTestRig, Assembly-CSharp-Editor");
var P = Protobot.EditorTools.MotionTestRig.TensionerParts;
var arm = P["swing arm"]; var up = Vector3.up;
if (cmd == "parts") {
    var pivot = new Vector3(-2.5f, 0f, 3.5f);
    var holes = arm.GetComponentsInChildren<Protobot.HoleCollider>(true).Where(x => Mathf.Abs(x.transform.forward.y) > 0.98f)
        .OrderBy(x => Vector3.ProjectOnPlane(x.transform.position - pivot, up).magnitude).ToList();
    var top = arm.GetComponent<Renderer>().bounds.max.y; var o = "";
    foreach (var far in new[] { 2.25f, 4.75f }) {   // z of the hole
        var h = holes.OrderBy(x => Mathf.Abs(x.transform.position.z - far)).First().transform.position;
        Protobot.EditorTools.MotionTestRig.Shaft(new Vector3(h.x, top + 0.1f, h.z), up, 3);
        var s = Protobot.EditorTools.MotionTestRig.Stand("SPKT-Normal-10T", new Vector3(h.x, top + 0.5f, h.z), true);
        P["arm sprocket " + far] = s; o += h.ToString("F2") + " ";
    }
    Physics.SyncTransforms(); return o + " neighbours come after a few steps";
}
if (cmd == "chain") {
    var c = Protobot.EditorTools.MotionTestRig.Chain(new List<GameObject> { P["arm sprocket 2.25"], P["arm sprocket 4.75"] });
    P["arm chain"] = c.gameObject; return "chain " + c.Path.Valid;
}
return "?";
