// (Play) a lone plate with a state copied: the paste ghost is its own mesh.
var go = Protobot.PartsManager.GeneratePart("PLTE-5-15", new Vector3(40, 0, 40), Quaternion.identity);
var saved = go.GetComponent<Protobot.SavedObject>();
var f = typeof(Protobot.Tools.PartClipboard).GetField("groupMesh", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
Protobot.Tools.PartClipboard.Copy(go);
var plain = f.GetValue(null) as Mesh;
saved.state = "test:1;";
Protobot.Tools.PartClipboard.Copy(go);
var edited = f.GetValue(null) as Mesh;
var verts = go.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh.vertexCount);
saved.state = "";
UnityEngine.Object.Destroy(go);
return "plain " + (plain == null ? "none" : plain.vertexCount.ToString()) + " edited " + (edited == null ? "none" : edited.vertexCount.ToString()) + " part verts " + verts;
