// (Play) opens a bar resting on another bar's standoffs (made from Temp/pt/orig/r57.pbb's parts): Temp/rest57.txt "old" or "new" rule. Simulates 0.15 s: how far the upper bar drops.
var old = System.IO.File.ReadAllText("Temp/rest57.txt").Trim() == "old";
var S = typeof(Protobot.Motion.Sandbox); var nb = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
S.GetField("StopsOff", nb).SetValue(null, old); S.GetField("GuidedOff", nb).SetValue(null, true); S.GetField("StrungOnly", nb).SetValue(null, true);
var frames = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor").GetMethod("Frames");
var data = Protobot.Builds.BuildFile.Read(System.IO.Path.GetFullPath("Temp/pt/orig/r57.pbb"));
var all = data.parts;
System.Func<Protobot.Builds.ObjectData, Vector3> P = p => new Vector3((float)p.xPos, (float)p.yPos, (float)p.zPos);
var bar = all.First(p => p.partId == "CCHL-1x2-25" && Mathf.Abs((float)p.xPos + 2.3f) < .05f && p.zPos < -9f);
var set = all.Where(p => p == bar || ((p.partId == "SCRW-1.00in" || p.partId == "SNDF-1/2in" || p.partId == "NUT-Lock") && Mathf.Abs((float)p.xPos + 2.55f) < 0.15f && p.zPos < -8.5f && (Mathf.Abs((float)p.yPos - 4.265f) < 0.12f || Mathf.Abs((float)p.yPos - 15.765f) < 0.12f))).ToList();
var up = Quaternion.AngleAxis(90f, Vector3.forward); var flip = Quaternion.AngleAxis(180f, Vector3.up); var made = new List<Protobot.Builds.ObjectData>(); var uid = 1;
System.Action<Protobot.Builds.ObjectData, bool> Add = (p, second) => {
    var at = P(p); var turn = p.GetRot();
    if (second) { at = new Vector3(-4.84f - at.x, at.y, -18.84f - at.z); turn = flip * turn; }
    at = up * at + Vector3.up * 8f; turn = up * turn; var e = turn.eulerAngles;
    made.Add(new Protobot.Builds.ObjectData { xPos = at.x, yPos = at.y, zPos = at.z, xRot = e.x, yRot = e.y, zRot = e.z, rColor = p.rColor, gColor = p.gColor, bColor = p.bColor, states = p.states, partId = p.partId, uid = uid++ }); };
foreach (var p in set) Add(p, false); foreach (var p in set) Add(p, true);
data.parts = made.ToArray();
Protobot.PartsManager.DestroyLoadedObjects(); UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>().LoadRecovered(data, null);
frames.Invoke(null, new object[] { 25 });
Protobot.Motion.Sandbox.FloorHeight = -40f; Protobot.Motion.Sandbox.Toggle(); UnityEditor.EditorApplication.isPaused = true; return "ready " + made.Count;