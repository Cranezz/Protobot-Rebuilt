// (Play) picks each arrow tip and the ball through ViewSnap.Pick (screen points from the gizmo), snaps, reads the camera
var vs = Protobot.Interface.ViewSnap.Instance;
var find = typeof(Protobot.Interface.ViewSnap).GetMethod("Find", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
if (!(bool)find.Invoke(vs, null)) return "gizmo not found";
var btn = GameObject.Find("Build Canvas").transform.Find("Camera Options/Orbit Button") as RectTransform;
var canvas = btn.GetComponentInParent<Canvas>().rootCanvas;
var uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
var orbitCam = GameObject.Find("Orbit Camera").GetComponent<Camera>();
var g = GameObject.Find("Orbit UI").transform;
var sb = new System.Text.StringBuilder();
foreach (var axis in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.zero }) {
    var vp = orbitCam.WorldToViewportPoint(g.position + axis * 1.35f * 0.85f);
    var r = btn.rect;
    var local = new Vector3(r.xMin + vp.x * r.width, r.yMin + vp.y * r.height, 0f);
    var screen = RectTransformUtility.WorldToScreenPoint(uiCam, btn.TransformPoint(local));
    var ok = vs.Pick(screen, out var from);
    sb.Append(axis + " -> " + (ok ? from.ToString() : "none") + "\n");
}
var cmd = System.IO.File.Exists("Temp/snap.txt") ? System.IO.File.ReadAllText("Temp/snap.txt").Trim() : "";
if (cmd == "top") Protobot.Interface.ViewSnap.Snap(Vector3.up);
if (cmd == "front") Protobot.Interface.ViewSnap.Snap(Vector3.forward);
if (cmd == "iso") Protobot.Interface.ViewSnap.Snap(Vector3.one);
sb.Append("camera forward " + Protobot.PivotCamera.Main.camera.transform.forward.ToString("F2") + " up " + Protobot.PivotCamera.Main.camera.transform.up.ToString("F2"));
return sb.ToString();
