var sb = new System.Text.StringBuilder();
foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
    if (g.name == "CAD Import") sb.Append("runner;");
foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(UnityEngine.FindObjectsSortMode.None))
    if (t.name == "Status") sb.Append("status[" + t.text.Split('\n')[0] + "] under " + t.transform.parent.parent.name + "/" + t.transform.parent.name + " active " + t.gameObject.activeInHierarchy + ";");
return sb.ToString();
