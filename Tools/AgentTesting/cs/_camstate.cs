var c = Camera.main; var sb = new System.Text.StringBuilder();
sb.AppendLine("cam " + c.transform.position + " fwd " + c.transform.forward + " mask " + c.cullingMask + " ortho " + c.orthographic + " enabled " + c.enabled);
var rs = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 0 && r.enabled && r.gameObject.activeInHierarchy).ToList();
var b = rs.Count > 0 ? rs[0].bounds : new Bounds(); foreach (var r in rs) b.Encapsulate(r.bounds);
sb.AppendLine("default renderers " + rs.Count + " bounds " + b.center + " " + b.size + " forced off " + rs.Count(r => r.forceRenderingOff));
return sb.ToString();
