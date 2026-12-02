var o = "";
foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
    if (t.name.Contains("Cube") || t.name.Contains("Orbit") || t.name.Contains("Axis") || t.name.Contains("Gizmo")) {
        var path = t.name; var p = t.parent; while (p != null) { path = p.name + "/" + path; p = p.parent; }
        o += path + " layer " + t.gameObject.layer + "\n";
    }
return o;
