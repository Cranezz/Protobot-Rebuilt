// Temp/partshot.txt: "ID" -> spawns it at (500,0,0), renders 4 views into Temp/partshot.png, removes it.
var id = System.IO.File.ReadAllText("Temp/partshot.txt").Trim();
var part = Protobot.PartsManager.GeneratePart(id, new Vector3(500, 0, 0), Quaternion.identity);
Physics.SyncTransforms();
var b = part.GetComponent<Renderer>().bounds;
var go = new GameObject("shotcam"); var cam = go.AddComponent<Camera>();
cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.85f, 0.85f, 0.85f); cam.fieldOfView = 30; cam.nearClipPlane = 0.05f; cam.farClipPlane = 100;
cam.cullingMask = ~0;
var rt = new RenderTexture(512, 512, 24); cam.targetTexture = rt;
var all = new Texture2D(1024, 1024, TextureFormat.RGB24, false);
var dirs = new[] { new Vector3(1, 0.6f, 1), new Vector3(-1, 0.4f, 0.3f), new Vector3(0, 1, 0.01f), new Vector3(0.2f, -0.5f, -1) };
var dist = b.extents.magnitude * 4.2f;
for (var i = 0; i < 4; i++) {
  go.transform.position = b.center + dirs[i].normalized * dist; go.transform.LookAt(b.center);
  cam.Render(); RenderTexture.active = rt;
  all.ReadPixels(new Rect(0, 0, 512, 512), (i % 2) * 512, (i / 2) * 512);
}
all.Apply(); RenderTexture.active = null;
System.IO.File.WriteAllBytes("Temp/partshot.png", all.EncodeToPNG());
var sb = new System.Text.StringBuilder("bounds " + b.center + " " + b.size + "\n");
foreach (var h in part.GetComponentsInChildren<Protobot.HoleCollider>(true)) sb.AppendLine("hole " + (h.transform.position - b.center).ToString("F3") + " fwd " + h.transform.forward.ToString("F2") + " " + h.transform.lossyScale.ToString("F3"));
UnityEngine.Object.Destroy(go); rt.Release(); UnityEngine.Object.Destroy(part);
return sb.ToString();
