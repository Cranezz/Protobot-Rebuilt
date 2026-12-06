var s = "";
foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshPro>(UnityEngine.FindObjectsSortMode.None)) { if (t.transform.parent == null || !t.transform.parent.name.StartsWith("Name plate")) continue; var r = t.GetComponent<UnityEngine.MeshRenderer>(); var m = r.sharedMaterial; s += "shader " + m.shader.name + " q " + m.renderQueue + " cull " + (m.HasProperty("_CullMode") ? m.GetFloat("_CullMode") : -1) + " lp " + t.transform.localPosition + " fwd " + t.transform.forward + " pos " + t.transform.position + " sorting " + r.sortingOrder + " shadow " + r.shadowCastingMode + " | "; break; }
var cam = UnityEngine.Camera.main; s += " near " + cam.nearClipPlane + " far " + cam.farClipPlane;
return s;
