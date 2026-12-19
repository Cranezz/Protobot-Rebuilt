var sb = new System.Text.StringBuilder();
foreach (var path in new[] { "Assets/ProtobotRebuilt/Prefabs/Plastic Insert.prefab", "Assets/ProtobotRebuilt/Prefabs/Metal Insert.prefab" }) {
  var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
  foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) {
    if (f.GetComponent<Protobot.HoleCollider>() != null || f.sharedMesh == null) continue;
    var b = f.sharedMesh.bounds; var t = f.transform;
    sb.AppendLine(path.Split('/')[3] + " " + f.name + " bounds " + b.min.ToString("F3") + " .. " + b.max.ToString("F3") + " localPos " + t.localPosition.ToString("F3") + " rot " + t.localEulerAngles.ToString("F1") + " scale " + t.localScale.ToString("F3") + " lossy " + t.lossyScale.ToString("F3"));
    // profile along z: max radius in xy per z band
    var v = f.sharedMesh.vertices; float z0 = b.min.z, z1 = b.max.z;
    for (int k = 0; k < 8; k++) { float a = z0 + (z1 - z0) * k / 8f, c = z0 + (z1 - z0) * (k + 1) / 8f; float r = 0; foreach (var p in v) if (p.z >= a && p.z <= c) r = Mathf.Max(r, new Vector2(p.x, p.y).magnitude); sb.AppendLine("   z " + a.ToString("F3") + ".." + c.ToString("F3") + " r " + r.ToString("F3")); }
  }
}
return sb.ToString();
