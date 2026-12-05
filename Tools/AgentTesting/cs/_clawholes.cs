var type = Protobot.PartsManager.GetPartType("VXMOTIONPARTS");
var d = type.GetComponentsInChildren<Protobot.PartData>(true).First(x => x.name.Contains("Claw"));
var sb = new System.Text.StringBuilder();
foreach (var h in d.GetComponentsInChildren<Protobot.HoleCollider>(true)) {
    var p = h.transform.localPosition; var f = h.transform.localRotation * Vector3.forward;
    if (Mathf.Abs(f.y) > 0.9f && Mathf.Abs(p.x) < 1.3f) sb.Append("y-hole " + p.ToString("F2") + " size " + h.transform.localScale.ToString("F2") + "\n");
}
var mesh = d.GetComponent<MeshFilter>().sharedMesh;
var v = mesh.vertices;
// top of the base near the back half: highest y of vertices with z > 0
sb.Append("max y back half " + v.Where(q => q.z > 0.5f).Max(q => q.y).ToString("F2") + ", min y " + v.Min(q => q.y).ToString("F2") + ", max y " + v.Max(q => q.y).ToString("F2"));
return sb.ToString();
