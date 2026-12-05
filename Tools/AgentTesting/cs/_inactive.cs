// (Play) parts switched off (left behind by the game)
var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList();
var off = all.Where(s => !s.gameObject.activeInHierarchy).Select(s => s.id).ToList();
return all.Count + " parts, off " + off.Count + ": " + string.Join(", ", off.GroupBy(x => x).Select(g => g.Key + " x" + g.Count()));
