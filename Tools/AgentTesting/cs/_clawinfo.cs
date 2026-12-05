var type = Protobot.PartsManager.GetPartType("VXMOTIONPARTS") ?? Resources.LoadAll<Protobot.PartType>("Part Prefabs").FirstOrDefault(p => p.id == "VXMOTIONPARTS");
if (type == null) return "no type";
var sb = new System.Text.StringBuilder();
foreach (var d in type.GetComponentsInChildren<Protobot.PartData>(true)) {
    if (!d.name.Contains("Claw")) continue;
    var mesh = d.GetComponent<MeshFilter>().sharedMesh;
    sb.Append(d.name + " p1 '" + d.param1Value + "' mesh " + mesh.bounds.size.ToString("F2") + " tris " + mesh.triangles.Length / 3 + " center " + mesh.bounds.center.ToString("F2") + "\n");
    foreach (var h in d.GetComponentsInChildren<Protobot.HoleCollider>(true))
        sb.Append("  hole " + h.transform.localPosition.ToString("F2") + " dir " + (h.transform.localRotation * Vector3.forward).ToString("F2") + " scale " + h.transform.localScale.ToString("F2") + " " + h.holeType + "\n");
}
return sb.Length == 0 ? "no claw in " + type.name : sb.ToString();
