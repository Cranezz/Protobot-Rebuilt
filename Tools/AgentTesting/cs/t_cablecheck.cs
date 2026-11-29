var o = new System.Text.StringBuilder();
foreach (var r in new[] { 5f, 10f, 18.5f, 19.5f, 25f }) o.Append("power route " + r + "\" -> " + Protobot.Motion.Wire.LengthFor(Protobot.Motion.WireKind.Power, r, 0) + " mm\n");
foreach (var r in new[] { 5f, 30f, 58f, 70f }) o.Append("smart route " + r + "\" -> " + Protobot.Motion.Wire.LengthFor(Protobot.Motion.WireKind.Smart, r, 0) + " mm\n");
foreach (var w in Protobot.Motion.Wire.Wires) {
    var name = w.GetComponent<Parts_List.PartName>();
    var price = Protobot.Builds.PartPrices.VexEach(w.gameObject);
    o.Append(name.name + " " + name.weightInGrams.ToString("F1") + " g  $" + price.ToString("F2") + "\n");
}
// how long a long cable with a fold takes to build (the routing tool does it every frame)
var line = new System.Collections.Generic.List<Vector3>();
for (var i = 0; i <= 200; i++) line.Add(new Vector3(i * 0.1f, Mathf.Sin(i * 0.05f), 0f));
var mesh = new Mesh();
var sw = System.Diagnostics.Stopwatch.StartNew();
for (var k = 0; k < 20; k++) Protobot.Motion.Wire.BuildMesh(mesh, line, Protobot.Motion.WireKind.Smart, Vector3.zero, line[0], Vector3.left, Vector3.up, line[line.Count - 1], Vector3.right, Vector3.up, false, false, 15f);
o.Append("BuildMesh 20\" smart + 15\" fold: " + (sw.ElapsedMilliseconds / 20f).ToString("F2") + " ms, " + mesh.vertexCount + " vertices\n");
UnityEngine.Object.Destroy(mesh);
return o.ToString();
