var o = GameObject.Find("Orbit UI");
if (o == null) return "no orbit ui";
var sb = new System.Text.StringBuilder();
foreach (var t in o.GetComponentsInChildren<Transform>(true)) {
    var mf = t.GetComponent<MeshFilter>();
    sb.Append(t.name + " pos " + t.position.ToString("F2") + " rot " + t.rotation.eulerAngles.ToString("F0") + " scale " + t.lossyScale.ToString("F2") + (mf != null && mf.sharedMesh != null ? " mesh " + mf.sharedMesh.name + " " + mf.sharedMesh.bounds.size.ToString("F2") : "") + (t.GetComponent<Camera>() != null ? " CAMERA" : "") + "\n");
}
var cam = GameObject.Find("Orbit Camera");
if (cam != null) sb.Append("orbit camera " + cam.transform.position.ToString("F2") + " rot " + cam.transform.rotation.eulerAngles.ToString("F0") + " parent " + (cam.transform.parent ? cam.transform.parent.name : "-") + " ortho " + cam.GetComponent<Camera>().orthographic + "\n");
sb.Append("main " + Protobot.PivotCamera.Main.camera.transform.rotation.eulerAngles.ToString("F0"));
var btn = GameObject.Find("Build Canvas").transform.Find("Camera Options/Orbit Button") as RectTransform;
sb.Append("\nbutton " + btn.rect + " comps " + string.Join(",", System.Linq.Enumerable.Select(btn.GetComponents<Component>(), c => c.GetType().Name)));
return sb.ToString();
