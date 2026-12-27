// (Play, a build open, Simulate off) starts Simulate with build 215's rules off, then on: the lifts it found (Interlocks) and how many spacer / standoff pairs it let collide.
var S = typeof(Protobot.Motion.Sandbox); var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static; var bi = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var outp = "";
foreach (var off in new[] { true, false }) {
  S.GetField("GuidedOff", bf).SetValue(null, off); S.GetField("StopsOff", bf).SetValue(null, off);
  if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle();
  Protobot.Motion.Sandbox.Toggle();
  var f = S.GetField("stopShapes", bi); var sb = UnityEngine.Object.FindObjectsByType<Protobot.Motion.Sandbox>(FindObjectsSortMode.None).OrderByDescending(x => ((System.Collections.IDictionary)f.GetValue(x)).Count).First();
  var cs = ((System.Collections.IDictionary)f.GetValue(sb)).Keys.Cast<Collider>().Where(c => c != null).ToList(); var near = S.GetMethod("Near", bf); var n = 0; var where = "";
  if (!off) for (var i = 0; i < cs.Count; i++) for (var j = i + 1; j < cs.Count; j++) { if (cs[i].attachedRigidbody == cs[j].attachedRigidbody) continue; var b = cs[i].bounds; b.Expand(0.2f); if (!b.Intersects(cs[j].bounds) || Physics.GetIgnoreCollision(cs[i], cs[j])) continue;
      if (Physics.ComputePenetration(cs[i], cs[i].transform.position, cs[i].transform.rotation, cs[j], cs[j].transform.position, cs[j].transform.rotation, out _, out _) || (bool)near.Invoke(null, new object[] { cs[i], cs[j] })) { n++; if (n < 4) where += " " + cs[i].bounds.center.ToString("F1"); } }
  outp += (off ? "old lifts " : " | new lifts ") + Protobot.Motion.Sandbox.Interlocks.Count + (off ? "" : " resting pairs " + n + where);
  Protobot.Motion.Sandbox.Toggle();
}
return outp;
