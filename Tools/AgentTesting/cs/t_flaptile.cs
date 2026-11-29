var o = new System.Text.StringBuilder();
foreach (var n in Protobot.Interface.PartsCatalog.Nodes) if (n.action == "zipflap" || n.action == "ziptie") o.Append(n.section + " / " + n.name + " icon " + (Protobot.Motion.StrandIcons.For(n.action) != null) + "\n");
var browser = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.PartsBrowser>();
var node = Protobot.Interface.PartsCatalog.Nodes.First(n => n.action == "zipflap");
typeof(Protobot.Interface.PartsBrowser).GetMethod("Choose", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(browser, new object[] { node });
var s = (Protobot.Motion.ZipTieUi.Settings)typeof(Protobot.Motion.ZipTieTool).GetField("settings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
o.Append("tool " + Protobot.Motion.ZipTieTool.Active + " flap " + s.flap + "\n");
Protobot.Motion.ZipTieTool.Stop();
return o.ToString();
