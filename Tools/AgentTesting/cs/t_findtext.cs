// (Play) every 3D text in the scene (TextMeshPro, TextMesh) with its path and first words
var sb = new System.Text.StringBuilder();
System.Func<Transform, string> path = null;
path = t => t.parent == null ? t.name : path(t.parent) + "/" + t.name;
foreach (var t in Resources.FindObjectsOfTypeAll<TMPro.TextMeshPro>()) if (t.gameObject.scene.IsValid()) sb.Append("TMP " + path(t.transform) + " active " + t.gameObject.activeInHierarchy + ": " + t.text.Substring(0, Mathf.Min(80, t.text.Length)) + "\n");
foreach (var t in Resources.FindObjectsOfTypeAll<TextMesh>()) if (t.gameObject.scene.IsValid()) sb.Append("TM " + path(t.transform) + " active " + t.gameObject.activeInHierarchy + ": " + t.text.Substring(0, Mathf.Min(80, t.text.Length)) + "\n");
return sb.Length == 0 ? "none" : sb.ToString();
