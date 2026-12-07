var o = GameObject.Find("Orbit UI");
var cam = GameObject.Find("Orbit Camera").GetComponent<Camera>();
var sb = new System.Text.StringBuilder();
sb.Append("orbit pos " + o.transform.position.ToString("F2") + " rot " + o.transform.eulerAngles.ToString("F0") + " lossy " + o.transform.lossyScale.ToString("F3") + " parent " + (o.transform.parent ? o.transform.parent.name : "-") + "\n");
sb.Append("cam pos " + cam.transform.position.ToString("F2") + " rot " + cam.transform.eulerAngles.ToString("F0") + " ortho " + cam.orthographic + " size " + cam.orthographicSize + " fov " + cam.fieldOfView + " near " + cam.nearClipPlane + " far " + cam.farClipPlane + " parent " + cam.transform.parent.name + " dist " + (cam.transform.position - o.transform.position).magnitude.ToString("F2") + " clear " + cam.clearFlags + " bg " + cam.backgroundColor);
foreach (Transform c in o.transform) sb.Append("\n child " + c.name + " local " + c.localPosition.ToString("F2") + " scale " + c.localScale.ToString("F3") + " active " + c.gameObject.activeSelf);
return sb.ToString();
