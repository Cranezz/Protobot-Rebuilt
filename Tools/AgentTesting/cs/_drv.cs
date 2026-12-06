var all = UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.GameObject>();
int n = 0; string info = "";
foreach (var g in all) if (g.name == "Cosmetics Driver") { n++; foreach (var c in g.GetComponents<UnityEngine.MonoBehaviour>()) info += " " + (c == null ? "missing" : c.GetType().Name + " enabled " + c.enabled + " active " + g.activeInHierarchy); }
return "drivers " + n + info + " unscaled " + UnityEngine.Time.unscaledTime + " frame " + UnityEngine.Time.frameCount;
