// (Play) Temp/nb.txt: "open N" (the Notebook on section N: 0 Pictures, 1 Parts, 2 Model, 3 Instructions, 4 Exploded, 5 Drawings) / "close".
var c = System.IO.File.ReadAllText("Temp/nb.txt").Trim().Split(' ');
if (c[0] == "close") { Protobot.Interface.NotebookPage.Close(); return "closed"; }
Protobot.Online.OnlineLaunch.CloseLaunchWindow();
Protobot.Interface.NotebookPage.Open();
var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
if (page == null) return "no page";
var t = typeof(Protobot.Interface.NotebookPage);
var sec = t.GetNestedType("Section", System.Reflection.BindingFlags.NonPublic);
t.GetMethod("Show", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(page, new object[] { System.Enum.ToObject(sec, int.Parse(c[1])) });
return "open " + c[1];
