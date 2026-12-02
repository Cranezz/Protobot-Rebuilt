GameObject src = null;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) if (s.id != null && s.id.StartsWith("CCHL") && s.gameObject.activeInHierarchy) { src = s.gameObject; break; }
var copy = Protobot.PartsManager.GeneratePart(src.GetComponent<Protobot.SavedObject>().id, src.transform.position + new Vector3(0.3f, 0.2f, 0.1f), src.transform.rotation * Quaternion.Euler(0, 20, 0));
Physics.SyncTransforms();
var mf = copy.GetComponent<MeshFilter>();
return "planted " + copy.name + " near " + src.name + " mesh readable " + (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable) + " verts " + (mf != null && mf.sharedMesh != null ? mf.sharedMesh.vertexCount : -1);
