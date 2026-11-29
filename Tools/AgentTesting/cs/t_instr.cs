// (Play, the Notebook page open) Build instructions. Temp/instr.txt: "open" (Notebook > Build instructions), "state",
// "page N", "pdf" / "pictures" (export), "close".
var cmd = System.IO.File.ReadAllText("Temp/instr.txt").Trim().Split(' ');
var t = typeof(Protobot.Interface.NotebookPage);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
if (cmd[0] == "open") {
    Protobot.Interface.Workspace.Switch(Protobot.Interface.Workspace.Kind.Notebook);
    var p0 = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
    var sectionType = t.GetNestedType("Section", System.Reflection.BindingFlags.NonPublic);
    t.GetMethod("Show", bf).Invoke(p0, new object[] { System.Enum.Parse(sectionType, "Instructions") });
}
var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
if (page == null) return "no page";
if (cmd[0] == "page") { t.GetMethod("ShowPage", bf).Invoke(page, new object[] { int.Parse(cmd[1]) - 1 }); }
if (cmd[0] == "pdf" || cmd[0] == "pictures") page.StartCoroutine((System.Collections.IEnumerator)t.GetMethod("Export", bf).Invoke(page, new object[] { cmd[0] == "pdf" }));
if (cmd[0] == "close") { Protobot.Interface.NotebookPage.Close(); return "closed"; }
var pages = (System.Collections.IList)t.GetField("pages", bf).GetValue(page);
var steps = (System.Collections.IList)t.GetField("steps", bf).GetValue(page);
var index = (int)t.GetField("pageIndex", bf).GetValue(page);
var status = (TMPro.TextMeshProUGUI)t.GetField("exportStatus", bf).GetValue(page);
return "steps " + (steps != null ? steps.Count : -1) + " pages " + pages.Count + " at " + (index + 1) + " exporting " + t.GetField("exporting", bf).GetValue(page) + " status '" + (status != null ? status.text : "") + "'";
