// (Play) Opens dialogs for pictures. Temp/dlg.txt: "save" (Save a version) / "go" (Go back) / "say TEXT" / "close".
var cmd = System.IO.File.ReadAllText("Temp/dlg.txt").Trim();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
if (cmd == "close") { Protobot.Interface.Dialog.CloseAll(); return "closed"; }
if (cmd.StartsWith("say ")) { Protobot.Interface.Interface.Say(cmd.Substring(4), false); return "said"; }
if (cmd == "save") { typeof(Protobot.Interface.TimelineView).GetMethod("SaveDialog", flags).Invoke(null, null); return "save"; }
return "?";
