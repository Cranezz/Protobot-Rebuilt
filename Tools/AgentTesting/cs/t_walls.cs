// (Play, simulating) every string wall joint (x, y, z limited): its body (mass, first parts), the frame, force.
var sb = Protobot.Motion.Sandbox.Instance;
var f = typeof(Protobot.Motion.Sandbox).GetField("bodies", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var list = ((System.Collections.IEnumerable)f.GetValue(sb)).Cast<object>().ToList();
var rbF = list[0].GetType().GetField("rb"); var nodesF = list[0].GetType().GetField("nodes");
System.Func<Rigidbody, string> Name = r => { if (r == null) return "world"; foreach (var b in list) if ((Rigidbody)rbF.GetValue(b) == r) return r.mass.ToString("0.000") + "[" + string.Join(",", ((System.Collections.Generic.List<GameObject>)nodesF.GetValue(b)).Where(x => x != null).Take(3).Select(x => x.name.Replace("(Clone)", "") + "#" + Protobot.Builds.Timeline.IdOf(x.GetComponent<Protobot.SavedObject>()))) + "]"; return r.name; };
var o = new System.Text.StringBuilder();
foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None))
    if (j.xMotion == ConfigurableJointMotion.Limited && j.yMotion == ConfigurableJointMotion.Limited)
        o.Append("wall on " + Name(j.GetComponent<Rigidbody>()) + " frame " + Name(j.connectedBody) + " force " + (j.currentForce.magnitude / 4.448f / Protobot.Motion.Sandbox.Newton).ToString("0.0") + "\n");
o.Append("685 -> " + Name(Protobot.Motion.Sandbox.BodyOf(Protobot.Builds.Timeline.Find(685))) + "; 116 -> " + Name(Protobot.Motion.Sandbox.BodyOf(Protobot.Builds.Timeline.Find(116))));
return o.ToString();
