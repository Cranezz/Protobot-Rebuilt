foreach (var p in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id.StartsWith("OVPN")).ToList()) UnityEngine.Object.Destroy(p.gameObject);
return "pins gone";
