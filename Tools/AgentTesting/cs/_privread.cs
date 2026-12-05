// Starts a read of the player's shared skills replay; the result goes to Temp/privread.txt.
System.IO.File.WriteAllText("Temp/privread.txt", "reading");
Protobot.Online.Accounts.LoadReplay(Protobot.Online.OnlineServices.PlayerId).ContinueWith(t => {
    var r = t.Result;
    System.IO.File.WriteAllText("Temp/privread.txt", r == null ? "none" : "score " + r.score + " cloaked " + r.cloaked + " parts " + r.build.parts.Length + " program " + (string.IsNullOrEmpty(r.build.code) ? "none" : r.build.code));
});
return "started";
