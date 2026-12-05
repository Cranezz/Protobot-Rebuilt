var id = "SHFT-High Strength-5.875";
var m = Protobot.CadImport.PartSignatures.Live(id);
var b = new UnityEngine.Bounds(m.vertices[0], UnityEngine.Vector3.zero); foreach (var v in m.vertices) b.Encapsulate(v);
var g = Protobot.PartsManager.GeneratePart(id, new UnityEngine.Vector3(100, 0, 100), UnityEngine.Quaternion.identity);
UnityEngine.Physics.SyncTransforms();
var rb = new UnityEngine.Bounds(); var first = true;
foreach (var r in g.GetComponentsInChildren<UnityEngine.MeshRenderer>()) { if (first) { rb = r.bounds; first = false; } else rb.Encapsulate(r.bounds); }
var res = "model (root frame) " + b.min.ToString("F2") + ".." + b.max.ToString("F2") + " | made at (100,0,100): root " + g.transform.position.ToString("F2") + " scale " + g.transform.localScale.ToString("F2") + " renderers " + rb.min.ToString("F2") + ".." + rb.max.ToString("F2");
UnityEngine.Object.Destroy(g);
return res;
