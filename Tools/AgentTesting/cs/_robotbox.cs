var at = new Vector3(-7.9f, 16.7f, -7.5f); var b = new Bounds(at, Vector3.zero);
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) { if (p == null || !p.activeInHierarchy) continue; foreach (var r in p.GetComponentsInChildren<MeshRenderer>()) { if (!r.enabled) continue; var c = r.bounds.center; if (new Vector2(c.x - at.x, c.z - at.z).magnitude < 22f) b.Encapsulate(r.bounds); } }
return "robot " + b.center.ToString("F1") + " size " + b.size.ToString("F1");
