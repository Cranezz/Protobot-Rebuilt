// (Simulating) every joint between bodies: names of a few parts either side, kind, and how far its two anchors are apart.
var inst = Protobot.Motion.Sandbox.Instance; if (inst == null) return "not simulating";
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var bodyOf = (System.Collections.IDictionary)typeof(Protobot.Motion.Sandbox).GetField("bodyOf", F).GetValue(inst);
var by = new System.Collections.Generic.Dictionary<Rigidbody, System.Collections.Generic.List<string>>();
foreach (System.Collections.DictionaryEntry e in bodyOf) { var b = e.Value; var r = (Rigidbody)b.GetType().GetField("rb").GetValue(b); if (r == null) continue; if (!by.ContainsKey(r)) by[r] = new System.Collections.Generic.List<string>(); by[r].Add(((GameObject)e.Key).GetComponent<Protobot.SavedObject>().id); }
System.Func<Rigidbody, string> N = r => { if (r == null) return "world"; if (!by.ContainsKey(r)) return r.name; var l = by[r]; if (l.Count > 100) return "FRAME"; return r.GetInstanceID() % 10000 + "[" + string.Join(" ", l.OrderBy(s => s.StartsWith("CCHL") ? 0 : s.StartsWith("GEAR") ? 1 : s.StartsWith("SNDF") ? 2 : s.StartsWith("SCRW") ? 3 : 4).Take(3)) + "]"; };
var sb = new System.Text.StringBuilder();
foreach (var j in UnityEngine.Object.FindObjectsByType<Joint>(FindObjectsSortMode.None)) {
    var a = j.GetComponent<Rigidbody>(); if (a == null) continue; var b = j.connectedBody;
    var pa = a.transform.TransformPoint(j.anchor); var pb = b != null ? b.transform.TransformPoint(j.connectedAnchor) : j.connectedAnchor;
    var c = j as ConfigurableJoint; var k = c == null ? j.GetType().Name : c.xMotion + "/" + c.yMotion + "/" + c.zMotion + " ang " + c.angularXMotion + "/" + c.angularYMotion;
    var ax = a.transform.TransformDirection(j.axis);
    sb.Append(pa.ToString("F1") + " " + N(a) + " -> " + N(b) + " " + k + " gap " + (pa - pb).magnitude.ToString("0.000") + " axis " + ax.ToString("F2") + "\n");
}
return string.Join("\n", sb.ToString().Split('\n').OrderBy(s => s));
