// (Play) build 188 strung stages: Temp/strungrig.txt "build" (three C-channels lying side by side 0.1" apart on the
// floor, web down, a 2" screw standing up through each; nothing fastens them together), "strings" (ropes base -> stage 1
// -> stage 2, after the screws connect), "sim", "push X Z LBF" (a steady push on stage 1), "read" (interlocks, stages'
// offsets from built), "stop"
var cmd = System.IO.File.ReadAllText("Temp/strungrig.txt").Trim().Split(' ');
var rigT = System.Type.GetType("Protobot.EditorTools.MotionTestRig, Assembly-CSharp-Editor");
System.Func<string, Vector3, Quaternion, GameObject> Make = (id, p, r) => (GameObject)rigT.GetMethod("Make").Invoke(null, new object[] { id, p, r });
System.Func<Vector3, Vector3, string, GameObject> Screw = (h, o, s) => (GameObject)rigT.GetMethod("Screw").Invoke(null, new object[] { h, o, s });
System.Func<Vector3, Vector3, GameObject> Nut = (f, i) => (GameObject)rigT.GetMethod("Nut").Invoke(null, new object[] { f, i });
var sb = new System.Text.StringBuilder();
var turn = Quaternion.AngleAxis(90f, Vector3.right);
var names = new[] { "strung base", "strung stage 1", "strung stage 2" };
var zs = new[] { 0f, 1.1f, 2.2f };
var posts = new[] { new Vector3(-3.0f, 0f, 0.25f), new Vector3(2.25f, 0f, 1.35f), new Vector3(-2.25f, 0f, 2.45f) };
if (cmd[0] == "build") {
  if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Stop();
  Protobot.PartsManager.DestroyLoadedObjects();
  rigT.GetMethod("Clear").Invoke(null, null);
  var ids = new[] { "CCHL-1x2-35", "CCHL-1x2-20", "CCHL-1x2-20" };
  for (var i = 0; i < 3; i++) Make(ids[i], new Vector3(i == 0 ? 0f : (i == 1 ? 1f : 0f), 0.055f, zs[i]), turn).name = names[i];
  Physics.SyncTransforms();
  foreach (var p in posts) { Screw(p, Vector3.down, "2.00in"); Nut(p + Vector3.up * 0.063f, Vector3.down); }
  return "built";
}
var parts = names.Select(n => GameObject.Find(n)).ToArray();
if (cmd[0] == "where") { foreach (var p in parts) { var b = p.GetComponentInChildren<Renderer>().bounds; sb.Append(p.name + " box " + b.min.ToString("F3") + " - " + b.max.ToString("F3") + "\n"); foreach (var h in p.GetComponentsInChildren<Protobot.HoleCollider>().Take(4)) sb.Append("   hole " + h.transform.position.ToString("F3") + " fwd " + h.transform.forward.ToString("F1") + "\n"); } return sb.ToString(); }
if (cmd[0] == "strings") {
  foreach (var line in Protobot.Motion.StringLine.All.ToList()) if (line != null) UnityEngine.Object.DestroyImmediate(line.gameObject);
  System.Func<Vector3, Protobot.Motion.BandPost> PostAt = at => { var ray = new Ray(at + new Vector3(0f, 1f, 3f), Vector3.back); Protobot.Motion.BandPost post; return Protobot.Motion.StringUi.PostAt(ray, out post) ? post : null; };
  foreach (var ab in new[] { new[] { 0, 1 }, new[] { 1, 2 } }) { var a = ab[0]; var b = ab[1];
    var nodes = new List<Protobot.Motion.StringNode>();
    foreach (var k in new[] { a, b }) { var post = PostAt(posts[k]); if (post == null) return "no post at " + posts[k]; nodes.Add(new Protobot.Motion.StringNode { post = post }); sb.Append("post on " + post.part.name + " at " + post.Center.ToString("F2") + "\n"); }
    var kind = Protobot.Motion.StringKind.Of("VEX");
    var path = Protobot.Motion.StringLine.PathOf(nodes, kind, 0f);
    if (!path.Valid) return sb + "path: " + path.problem;
    var gen = Protobot.PartsManager.GetPartType("STRG").GetComponent<Protobot.PartGenerator>();
    gen.param1.value = kind.key;
    var obj = gen.Generate(nodes[0].post.Center, Quaternion.identity);
    obj.GetComponent<Protobot.Motion.StringLine>().Set(nodes, path.tight + 0.5f, 0f);
    sb.Append("rope " + a + "-" + b + "\n");
  }
  return sb.ToString();
}
if (cmd[0] == "sim") { Protobot.Motion.Sandbox.Begin(); return "sim " + Protobot.Motion.Sandbox.Running; }
if (cmd[0] == "stop") { Protobot.Motion.Sandbox.Stop(); return "stopped"; }
if (cmd[0] == "push") {
  var rb = Protobot.Motion.Sandbox.BodyOf(parts[1]);
  var cf = rb.GetComponent<ConstantForce>(); if (cf == null) cf = rb.gameObject.AddComponent<ConstantForce>();
  var inv = System.Globalization.CultureInfo.InvariantCulture;
  cf.force = new Vector3(float.Parse(cmd[1], inv), 0f, float.Parse(cmd[2], inv)).normalized * float.Parse(cmd[3], inv) * 4.448f * 39.37f;
  return "push " + cf.force;
}
sb.Append("interlocks " + Protobot.Motion.Sandbox.Interlocks.Count + "\n");
foreach (var i in Protobot.Motion.Sandbox.Interlocks) sb.Append("  " + (i.a ? i.a.name : "-") + " on " + (i.b ? i.b.name : "-") + " down " + i.down.ToString("F2") + " up " + i.up.ToString("F2") + "\n");
if (Protobot.Motion.Sandbox.Running) foreach (var p in parts) { var c = p.transform.position; sb.Append(p.name + " moved " + (Protobot.Motion.Sandbox.SimPoint(p, c) - c).ToString("F2") + "\n"); }
return sb.ToString();
