var parts = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.gameObject.activeInHierarchy).ToList();
var sb = new System.Text.StringBuilder();
foreach (var s in parts.Where(p => p.id.StartsWith("UCHL") || p.id.StartsWith("CCHL-1x2-15") || p.id == "BRAN"))
    sb.Append(s.id + " at " + s.transform.position.ToString("F1") + " fastened to " + Protobot.GroupManager.Neighbours(s.gameObject).Count() + ": " + string.Join(",", Protobot.GroupManager.Neighbours(s.gameObject).Select(n => n.GetComponent<Protobot.SavedObject>()?.id)) + "\n");
return sb.ToString();
