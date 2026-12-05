var nl = System.Environment.NewLine; var sb = new System.Text.StringBuilder();
var h = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.HingePart>();
foreach (var start in new[] { h.gameObject }.Concat(Protobot.GroupManager.Neighbours(h.Leaf.gameObject))) {
  if (start == null) continue;
  System.Collections.Generic.List<GameObject> g;
  Protobot.GroupManager.TryGetGroup(start, out g);
  sb.Append(start.name + " group: " + (g == null ? "none" : string.Join(", ", g.Select(o => o.name))) + nl);
}
var u = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.UniversalJoint>();
var ok = u.BeginAim(true);
sb.Append("uj aim far " + ok + nl);
if (ok) { u.AimTo(Quaternion.AngleAxis(30f, u.transform.right) * u.FarOut); u.EndAim(); sb.Append("bend now " + u.Bend.ToString("F1") + nl); }
return sb.ToString();
