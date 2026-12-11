// (Play) Temp/openwin.txt: online | sheet | closeonline | closesheet
var c = System.IO.File.ReadAllText("Temp/openwin.txt").Trim();
if (c == "online") { Protobot.Online.OnlineWindow.Open(); return "online"; }
if (c == "sheet") { Protobot.Polycarb.SheetEditor.Open(); return "sheet"; }
if (c == "closeonline") { Protobot.Online.OnlineWindow.Close(); return "closed"; }
return "?";
