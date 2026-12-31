// (Play, building) the String tool's post for a click on each spacer round the winch gears, from the side and from the front corner
var o = new System.Text.StringBuilder();
var line = new System.Collections.Generic.List<Vector3> { new Vector3(-13.80f, 7.73f, -31.34f), new Vector3(-14.30f, 8.23f, -31.34f), new Vector3(-14.80f, 7.74f, -31.34f), new Vector3(-14.30f, 8.23f, -30.46f), new Vector3(-14.30f, 7.73f, -31.34f) };
foreach (var at in line) foreach (var off in new[] { new Vector3(0f, 8f, 0f), new Vector3(8f, 2f, 0f), new Vector3(-8f, 2f, 0f), new Vector3(-5f, 6f, -2f) }) {
  Protobot.Motion.BandPost post; var eye = at + off;
  if (!Protobot.Motion.StringUi.PostAt(new Ray(eye, (at - eye).normalized), out post) || post == null) { o.Append(at.ToString("F2") + " from " + off + ": none\n"); continue; }
  var route = new System.Collections.Generic.List<Protobot.Motion.StringNode> { new Protobot.Motion.StringNode { post = post } };
  o.Append(at.ToString("F2") + " from " + off + ": " + (post.part != null ? post.part.name : "-") + " what " + post.what + " r " + post.radius.ToString("F2") + " at " + post.Center.ToString("F2") + " winds " + Protobot.Motion.StandoffWinch.Winds(post) + " drum " + Protobot.Motion.StringUi.IsDrum(post) + "\n"); }
return o.ToString();
