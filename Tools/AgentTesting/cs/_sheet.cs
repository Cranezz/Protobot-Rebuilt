// (Play) Temp/sheet.txt: "open" (the plastic editor with a 3 x 5 rectangle drawn) / "close". Nothing is saved.
var c = System.IO.File.ReadAllText("Temp/sheet.txt").Trim();
var ed = Protobot.Polycarb.SheetEditor.Instance;
if (c == "close") { if (ed != null) ed.Close(); return "closed"; }
Protobot.Online.OnlineLaunch.CloseLaunchWindow();
if (ed != null) ed.Close();
Protobot.Polycarb.SheetEditor.Open();
ed = Protobot.Polycarb.SheetEditor.Instance;
var m = ed.GetType().GetMethod("AddRectangle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
if (m != null) m.Invoke(ed, new object[] { new Vector2(0f, 0f), new Vector2(3f, 5f) });
return "open " + (m != null);
