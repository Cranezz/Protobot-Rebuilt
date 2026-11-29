var n = 0;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).ToList())
    if (s.id != null && s.id.StartsWith("FWHL")) { UnityEngine.Object.Destroy(s.gameObject); n++; }
return "removed " + n + " flex wheels";
