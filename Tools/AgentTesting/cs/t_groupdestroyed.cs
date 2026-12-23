// #41: a destroyed GameObject left in GroupManager's graph must not make GetGroup throw.
var a = new UnityEngine.GameObject("ga"); var b = new UnityEngine.GameObject("gb"); var c = new UnityEngine.GameObject("gc");
Protobot.GroupManager.Link(a, b); Protobot.GroupManager.Link(b, c);
UnityEngine.Object.DestroyImmediate(c);
string r;
try {
  System.Collections.Generic.List<UnityEngine.GameObject> g;
  bool ok = Protobot.GroupManager.TryGetGroup(a, out g);
  r = "ok " + ok + " count " + (g == null ? -1 : g.Count);
  Protobot.GroupManager.Remove(b);
  r += " removeOK";
} catch (System.Exception e) { r = "THREW " + e.GetType().Name; }
UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b);
return r;
