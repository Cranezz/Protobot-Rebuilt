// Edit mode: removes import windows/runners a script left in the open scene (not saved).
var n = 0;
foreach (var g in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Transform>()) {
    if (g == null || g.hideFlags != UnityEngine.HideFlags.None || !g.gameObject.scene.IsValid()) continue;
    if (g.name == "CAD Import" || g.name == "Dialog Import robot from CAD" || g.name == "Part Shape Baker" || g.name == "CAD Test Store") { UnityEngine.Object.DestroyImmediate(g.gameObject); n++; }
}
return "removed " + n + ", scene dirty " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
