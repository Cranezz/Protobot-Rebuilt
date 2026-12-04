var n = 0;
foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None))
    if (g.name == "CAD Import" || g.name == "Dialog Import robot from CAD") { UnityEngine.Object.Destroy(g.gameObject); n++; }
return "closed " + n;
