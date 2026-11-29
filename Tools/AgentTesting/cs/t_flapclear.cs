foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Flap pin").ToList()) UnityEngine.Object.Destroy(t.gameObject);
return "cleared";
