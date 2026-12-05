var sb = new System.Text.StringBuilder();
foreach (var go in Resources.LoadAll<GameObject>("Part Prefabs")) {
  var pt = go.GetComponent<Protobot.PartType>();
  if (pt == null) continue;
  foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name.Contains("Mecanum")) sb.AppendLine(pt.id + " | " + t.name + " | " + (t.GetComponent<MeshFilter>() != null ? t.GetComponent<MeshFilter>().sharedMesh.bounds.size.ToString("F3") : "-"));
}
sb.AppendLine("playing " + Application.isPlaying);
return sb.ToString();
