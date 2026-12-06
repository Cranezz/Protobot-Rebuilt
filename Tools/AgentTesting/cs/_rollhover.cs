// Tool open, mouse over the first rig sprocket's rim (Temp/rollrig.txt), then: is the preview up?
var c = System.IO.File.ReadAllText("Temp/rollrig.txt").Trim().Split(' ');
var at = new UnityEngine.Vector3(float.Parse(c[0]), float.Parse(c[1]), float.Parse(c[2]));
var cmd = System.IO.File.ReadAllText("Temp/rolltool.txt").Trim();
if (cmd == "point") {
  if (!Protobot.Motion.BandRollerTool.Active) Protobot.Motion.BandRollerTool.Begin();
  var cam = UnityEngine.Camera.main;
  cam.transform.position = at + new UnityEngine.Vector3(-6f, 4f, 10f);
  cam.transform.LookAt(at);
  var rim = Protobot.Motion.BandRoller.RimOf(null);
  Protobot.Editor.Playtest.PointAt(at + UnityEngine.Vector3.up * 1.7f);
  return "pointed";
}
var preview = UnityEngine.GameObject.Find("Band Roller Preview");
var labels = UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>(UnityEngine.FindObjectsSortMode.None).Where(t => t.text.Contains("roller") || t.text.Contains("sprocket")).Select(t => t.text.Replace("\n", " | ")).ToList();
return "preview " + (preview != null && preview.activeSelf) + " verts " + (preview != null ? preview.GetComponent<UnityEngine.MeshFilter>().sharedMesh.vertexCount : 0) + "\n" + string.Join("\n", labels);
