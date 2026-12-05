var g = Protobot.Game.SkillsGame.Current; var t = typeof(Protobot.Game.SkillsGame); var bf = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var ghost = t.GetField("preloadGhost", bf).GetValue(g) as UnityEngine.Transform;
var lb = t.GetField("leftBehind", bf).GetValue(g) as System.Collections.ICollection;
var stock = t.GetProperty("PreloadStock", bf)?.GetValue(g);
var mf = ghost == null ? 0 : ghost.GetComponentsInChildren<UnityEngine.MeshFilter>().Length;
var readable = ghost == null ? "" : string.Join(",", System.Linq.Enumerable.Select(ghost.GetComponentsInChildren<UnityEngine.MeshFilter>(), f => f.sharedMesh == null ? "null" : f.sharedMesh.isReadable.ToString()));
return "ghost " + (ghost != null) + " stock " + (stock != null) + " filters " + mf + " readable " + readable + " leftBehind " + (lb == null ? -1 : lb.Count);
