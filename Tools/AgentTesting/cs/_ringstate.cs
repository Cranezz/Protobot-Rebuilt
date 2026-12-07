var T = typeof(Protobot.Motion.TurnDrag); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
T.GetField("ringVersion", F).SetValue(null, -1L); System.Threading.Thread.Sleep(10);
var rp = T.GetField("ringPart", F).GetValue(null) as GameObject; var rt = T.GetField("ringTarget", F).GetValue(null);
var allowed = T.GetProperty("Allowed", F).GetValue(null);
return "allowed " + allowed + " selected " + (Protobot.Tools.SelectTool.SelectedPart ? Protobot.Tools.SelectTool.SelectedPart.name : "-") + " ringPart " + (rp ? rp.name : "-") + " target " + (rt != null) + " mouse " + (Protobot.MouseInput.CurrentMouse != null) + " tool " + Protobot.Interface.ToolRail.Current;
