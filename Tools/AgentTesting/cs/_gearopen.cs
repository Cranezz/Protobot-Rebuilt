// (Play) For the gear in Temp/gearholes.txt: rays along its axis (local z) through a 1/4" grid; which grid points are open (no mesh hit) inside the pitch radius.
var key = System.IO.File.ReadAllText("Temp/gearholes.txt").Trim();
GameObject g = null;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) if (s.gameObject.activeInHierarchy && s.id.Contains(key)) { g = s.gameObject; break; }
var mf = g.GetComponentInChildren<MeshFilter>();
var probe = new GameObject("probe"); probe.layer = 2;
var mc = probe.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
probe.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation); probe.transform.localScale = mf.transform.lossyScale;
Physics.SyncTransforms();
var sb = new System.Text.StringBuilder("bounds " + mf.sharedMesh.bounds.ToString("F3") + " scale " + mf.transform.lossyScale.ToString("F3") + "\n");
var ax = g.transform.forward;
for (float y = -1.0f; y <= 1.01f; y += 0.0625f) {
  for (float x = -1.0f; x <= 1.01f; x += 0.0625f) {
    var p = g.transform.TransformPoint(new Vector3(x, y, 0));
    RaycastHit h; bool hit = mc.Raycast(new Ray(p - ax * 2f, ax), out h, 4f);
    sb.Append(hit ? "#" : ".");
  }
  sb.Append("\n");
}
UnityEngine.Object.Destroy(probe);
return sb.ToString();
