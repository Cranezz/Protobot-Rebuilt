var sb = new System.Text.StringBuilder();
foreach (var sp in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (!sp.id.StartsWith("SCRW") || sp.transform.position.y < 6.5f || sp.transform.position.y > 8f) continue;
    sb.Append(sp.id + sp.transform.position.ToString("F2") + " state '" + sp.state + "' n: " + string.Join(", ", Protobot.GroupManager.Neighbours(sp.gameObject).Select(n => n.GetComponent<Protobot.SavedObject>().id + n.transform.position.ToString("F1"))) + "\n");
}
return sb.ToString();
