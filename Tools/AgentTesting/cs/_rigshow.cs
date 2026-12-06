var parts = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy) parts.Add(p);
try { var r = Protobot.Online.CosmeticRig.Show(0, parts, Protobot.Online.Cosmetics.Loadout, "test"); return "parts " + parts.Count + " rig " + (r == null ? "null" : r.transform.childCount + " children"); }
catch (System.Exception e) { return "threw " + e; }
