var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("VexPartImporter")).FirstOrDefault(x => x != null);
if (t == null) return "no importer";
t.GetMethod("ImportMatching").Invoke(null, new object[] { "Motion Parts" });
return "started";
