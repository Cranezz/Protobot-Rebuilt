// Selects the part whose middle is nearest Temp/selnear.txt "X,Y,Z" in the Transform tool (no camera move).
var v = System.IO.File.ReadAllText("Temp/selnear.txt").Trim().Split(',');
var at = new Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2]));
var mgr = GameObject.Find("Primary Selection Manager").GetComponent<Protobot.SelectionSystem.SelectionManager>();
Protobot.Interface.ToolRail.Select("Transform");
GameObject part = null; var bd = 1e9f;
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) { if (p == null || !p.activeInHierarchy) continue; var rs = p.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); var d = (b.center - at).magnitude; if (d < bd) { bd = d; part = p; } }
mgr.SetCurrent(new Protobot.SelectionSystem.ObjectSelection { gameObject = part });
return "selected " + part.name + " " + bd.ToString("F2");
