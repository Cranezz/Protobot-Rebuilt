var sb = new System.Text.StringBuilder();
foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    if (c.isRootCanvas) sb.AppendLine(c.name + " " + c.renderMode + " layer " + c.gameObject.layer);
return sb.ToString();
