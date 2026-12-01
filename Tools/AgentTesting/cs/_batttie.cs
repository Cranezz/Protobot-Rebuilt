// (Play) zip-tying a battery onto a C-channel with the zip tie tool's own code; then what holds it
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
var origin = new Vector3(140f, 0f, 100f);
var ch = Protobot.EditorTools.MotionTestRig.Make("CCHL-1x2-25", origin + new Vector3(0, 0.5f, 0), Quaternion.Euler(-90, 0, 0));
Physics.SyncTransforms();
var b = ch.GetComponentInChildren<Renderer>().bounds;
var along = b.size.x > b.size.z ? Vector3.right : Vector3.forward;
var across = Vector3.Cross(Vector3.up, along);
var batt = Protobot.EditorTools.MotionTestRig.Make("BTRY", Vector3.zero, Quaternion.LookRotation(Vector3.up, across));
Physics.SyncTransforms();
var bb = batt.GetComponent<Renderer>().bounds;
batt.transform.position += new Vector3(b.center.x - bb.center.x, b.max.y - bb.min.y, b.center.z - bb.center.z);
Physics.SyncTransforms();
bb = batt.GetComponent<Renderer>().bounds;
Protobot.Motion.ZipTieTool.Begin();
var tool = UnityEngine.Object.FindFirstObjectByType<Protobot.Motion.ZipTieTool>();
System.Func<Vector3, Vector3, Protobot.Motion.BandPost> At = (p, dir) => { Protobot.Motion.BandPost post; return Protobot.Motion.ZipTieTool.ThingAt(new Ray(p - dir * 6f, dir), out post) ? post : null; };
var c = b.center;
var posts = new System.Collections.Generic.List<Protobot.Motion.BandPost> {
    At(new Vector3(c.x, bb.max.y - 0.05f, c.z) + across * 3f, -across),
    At(new Vector3(c.x, bb.max.y - 0.05f, c.z) - across * 3f, across),
    At(new Vector3(c.x, b.min.y + 0.05f, c.z) - across * 3f, across),
    At(new Vector3(c.x, b.min.y + 0.05f, c.z) + across * 3f, -across),
};
var s = "posts: " + string.Join(" | ", posts.Select(p => p == null ? "null" : (p.what ?? "?") + " on " + (p.part != null ? p.part.name : "-")));
if (posts.All(p => p != null)) s += " made " + typeof(Protobot.Motion.ZipTieTool).GetMethod("Make", flags).Invoke(tool, new object[] { posts, null });
Protobot.Motion.ZipTieTool.Stop();
Physics.SyncTransforms();
var tie = Protobot.Motion.ZipTie.All.LastOrDefault();
if (tie != null) s += " | tie: " + tie.Describe().Replace("\n", " / ") + " pairs " + string.Join(",", tie.Pairs().Select(pr => (pr.a.part != null ? pr.a.part.name : "-") + "-" + (pr.b.part != null ? pr.b.part.name : "-") + (pr.clamp ? " held" : " loose")));
s += " | battery neighbours " + string.Join(",", Protobot.GroupManager.Neighbours(batt).Select(n => n.name));
return s;
