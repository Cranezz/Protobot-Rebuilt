var n = 0; var on = 0; var lay = ""; string mat = "";
foreach (var t in UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Transform>()) if (t.name.StartsWith("Overlay ") && t.gameObject.scene.IsValid()) { n++; if (t.gameObject.activeInHierarchy) on++; lay = UnityEngine.LayerMask.LayerToName(t.gameObject.layer); var r = t.GetComponent<UnityEngine.Renderer>(); if (r != null) mat = r.sharedMaterial?.shader?.name + " en " + r.enabled; }
return "overlays " + n + " active " + on + " layer " + lay + " " + mat + " loadout " + Protobot.Online.Cosmetics.Loadout;
