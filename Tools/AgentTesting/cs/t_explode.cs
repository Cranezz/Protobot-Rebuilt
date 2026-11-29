// (Play, a build loaded) the Notebook's Exploded view. Temp/explode.txt:
//   open                         Notebook > Exploded view
//   set AMOUNT WAY FAST LINES    amount 0-1, way 0 middle / 1 sideways / 2 upward, fasteners out 0/1, trace lines 0/1
//   angle N                      the Pictures angle preset N (0 front right .. 5 top), framed again
//   save                         saves a picture; returns its path
//   close
var cmd = System.IO.File.ReadAllText("Temp/explode.txt").Trim().Split(' ');
var t = typeof(Protobot.Interface.NotebookPage);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var sf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var inv = System.Globalization.CultureInfo.InvariantCulture;
if (cmd[0] == "open") {
    var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
    Protobot.Interface.Workspace.Switch(Protobot.Interface.Workspace.Kind.Notebook);
}
var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
if (page == null) return "no page";
var sectionType = t.GetNestedType("Section", System.Reflection.BindingFlags.NonPublic);
if (cmd[0] == "open") t.GetMethod("Show", bf).Invoke(page, new object[] { System.Enum.Parse(sectionType, "Exploded") });
if (cmd[0] == "set") {
    t.GetProperty("ExplodeAmount", sf).SetValue(null, float.Parse(cmd[1], inv));
    t.GetProperty("ExplodeWay", sf).SetValue(null, int.Parse(cmd[2]));
    t.GetProperty("ExplodeFasteners", sf).SetValue(null, cmd[3] == "1");
    t.GetProperty("ExplodeLinesOn", sf).SetValue(null, cmd[4] == "1");
    t.GetMethod("PoseExploded", bf).Invoke(page, null);
    t.GetMethod("FitExploded", bf).Invoke(page, null);
}
if (cmd[0] == "angle") {
    var view = (Protobot.Interface.RobotPicture)t.GetField("view", bf).GetValue(page);
    var angles = (System.Array)t.GetField("Angles", sf).GetValue(null);
    var entry = angles.GetValue(int.Parse(cmd[1]));
    var from = (Vector3)entry.GetType().GetField("Item2").GetValue(entry);
    var stands = t.GetField("explodeStands", bf).GetValue(page);
    var box = (Bounds?)stands.GetType().GetMethod("ShownBounds").Invoke(stands, null);
    view.FitBox(box.Value, from, 4f / 3f);
}
if (cmd[0] == "save") {
    t.GetMethod("Save", bf, null, new[] { typeof(string) }, null).Invoke(page, new object[] { "exploded" });
    var newest = new System.IO.DirectoryInfo(Protobot.Builds.PictureSaver.Folder).GetFiles("*.png");
    System.Array.Sort(newest, (a, b) => b.LastWriteTime.CompareTo(a.LastWriteTime));
    return newest.Length > 0 ? newest[0].FullName : "none";
}
if (cmd[0] == "close") { Protobot.Interface.NotebookPage.Close(); return "closed"; }
var data = (System.Collections.IDictionary)t.GetField("explodeData", bf).GetValue(page);
var fasteners = 0;
foreach (var v in data.Values) if ((bool)v.GetType().GetField("fastener").GetValue(v)) fasteners++;
var lines = (Transform)t.GetField("explodeLines", bf).GetValue(page);
var shownLines = 0;
if (lines != null) foreach (Transform l in lines) if (l.gameObject.activeSelf) shownLines++;
return "parts " + data.Count + " fasteners " + fasteners + " lines " + shownLines;
