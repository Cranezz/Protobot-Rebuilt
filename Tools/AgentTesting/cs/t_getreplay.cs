// (Play, signed in) the driving skills leaderboard's top 10 to Temp/getreplay.txt; Temp/getreplay_id.txt holding a
// player id instead downloads that player's replay to Temp/top.pbr.
System.IO.File.WriteAllText("Temp/getreplay.txt", "working");
var id = System.IO.File.Exists("Temp/getreplay_id.txt") ? System.IO.File.ReadAllText("Temp/getreplay_id.txt").Trim() : "";
var outFile = System.IO.Path.GetFullPath("Temp/getreplay.txt");
var pbr = System.IO.Path.GetFullPath("Temp/top.pbr");
if (id.Length == 0) {
    Protobot.Online.Accounts.Leaderboard(10, false).ContinueWith(t => {
        var sb = new System.Text.StringBuilder();
        if (t.Exception != null) sb.Append("error " + t.Exception.Message);
        else foreach (var e in t.Result.top) sb.Append(e.rank + "\t" + e.name + "\t" + e.score + "\t" + e.playerId + "\n");
        System.IO.File.WriteAllText(outFile, sb.ToString());
    });
    return "board…";
}
Protobot.Online.Accounts.LoadReplay(id, false).ContinueWith(t => {
    if (t.Exception != null || t.Result == null) { System.IO.File.WriteAllText(outFile, "no replay " + (t.Exception != null ? t.Exception.Message : "")); return; }
    var bytes = (byte[])typeof(Protobot.Game.Replays).GetMethod("ToBytes", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { t.Result });
    System.IO.File.WriteAllBytes(pbr, bytes);
    System.IO.File.WriteAllText(outFile, "replay " + pbr + " robot " + t.Result.robot + " score " + t.Result.score + " parts " + (t.Result.build != null && t.Result.build.parts != null ? t.Result.build.parts.Length : -1));
});
return "replay " + id + "…";
