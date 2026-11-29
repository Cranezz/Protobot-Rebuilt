// (Play, a build loaded) the Notebook's Drawings. Temp/drawing.txt: "open" (Notebook > Drawings), "box 0/1" (the 18" box),
// "png" / "pdf" (save; returns the file), "close".
var cmd = System.IO.File.ReadAllText("Temp/drawing.txt").Trim().Split(' ');
var t = typeof(Protobot.Interface.NotebookPage);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var sf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
if (cmd[0] == "open") {
    var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
    Protobot.Interface.Workspace.Switch(Protobot.Interface.Workspace.Kind.Notebook);
}
var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
if (page == null) return "no page";
var sectionType = t.GetNestedType("Section", System.Reflection.BindingFlags.NonPublic);
var show = t.GetMethod("Show", bf);
if (cmd[0] == "open") show.Invoke(page, new object[] { System.Enum.Parse(sectionType, "Drawings") });
if (cmd[0] == "box") {
    t.GetProperty("DrawingBox", sf).SetValue(null, cmd[1] == "1");
    show.Invoke(page, new object[] { System.Enum.Parse(sectionType, "Drawings") });
}
if (cmd[0] == "png" || cmd[0] == "pdf") {
    t.GetMethod("SaveDrawing", bf).Invoke(page, new object[] { cmd[0] == "pdf" });
    var files = new System.IO.DirectoryInfo(Protobot.Builds.PictureSaver.Folder).GetFiles("*drawing*." + cmd[0]);
    System.Array.Sort(files, (a, b) => b.LastWriteTime.CompareTo(a.LastWriteTime));
    return files.Length > 0 ? files[0].FullName + " " + files[0].Length : "none";
}
if (cmd[0] == "close") { Protobot.Interface.NotebookPage.Close(); return "closed"; }
var sheet = t.GetField("drawing", bf).GetValue(page);
if (sheet == null) return "no drawing";
var st = sheet.GetType();
var box = (Bounds)st.GetField("box").GetValue(sheet);
return "size " + box.size + " scale " + st.GetField("scale").GetValue(sheet) + " lines " + ((System.Collections.IList)st.GetField("lines").GetValue(sheet)).Count
    + " texts " + ((System.Collections.IList)st.GetField("texts").GetValue(sheet)).Count;
