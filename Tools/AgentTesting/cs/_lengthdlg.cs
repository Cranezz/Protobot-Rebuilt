GameObject part = null; string t, s; int n;
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy && Protobot.Tools.PartLength.CanChange(p, out t, out s, out n) && p.GetComponent<Protobot.SavedObject>().id.StartsWith("CCHL")) { part = p; break; }
Protobot.Tools.PartLength.Edit(part, part.transform.position + part.transform.right);
return "open";
