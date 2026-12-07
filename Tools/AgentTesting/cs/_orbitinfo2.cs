var o = GameObject.Find("Orbit UI");
var sb = new System.Text.StringBuilder();
foreach (var t in o.GetComponentsInChildren<Transform>(true))
    sb.Append(t.name + ": " + string.Join(",", System.Linq.Enumerable.Select(t.GetComponents<Component>(), c => c.GetType().Name)) + "\n");
var lr = o.GetComponentInChildren<LineRenderer>();
if (lr != null) { var pts = new Vector3[lr.positionCount]; lr.GetPositions(pts); sb.Append("line " + lr.name + " world " + lr.useWorldSpace + " " + string.Join(" ", System.Linq.Enumerable.Select(pts, p => p.ToString("F2")))); }
var cam = GameObject.Find("Orbit Camera").GetComponent<Camera>();
sb.Append("\ncam fov " + cam.fieldOfView + " target " + (cam.targetTexture != null ? cam.targetTexture.name : "screen") + " rect " + cam.rect + " pixelRect " + cam.pixelRect + " mask " + cam.cullingMask);
return sb.ToString();
