// Shares a copy of the test replay with a program in it while private, then reads back whether the program went up
// (Temp/privread.txt; then cs/_privread.cs). The editor's test guest only.
if (Protobot.Online.Accounts.Username != null && Protobot.Online.Accounts.Username != "") return "signed in to an account: not on a real account";
var r = Protobot.Game.Replays.FromBytes(System.IO.File.ReadAllBytes("C:/Users/kille/AppData/LocalLow/Protobot/ProtobotRebuiltV2/Replays/2026-12-01 08-12-43 Untitled 8.pbr"));
r.build.code = "print('secret')";
UnityEngine.PlayerPrefs.SetInt("V2.Replay.Private", 1);
var m = typeof(Protobot.Online.Accounts).GetMethod("StoreReplay", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
System.IO.File.WriteAllText("Temp/privread.txt", "storing");
var task = (System.Threading.Tasks.Task)m.Invoke(null, new object[] { r, false });
task.ContinueWith(t => System.IO.File.WriteAllText("Temp/privread.txt", "stored " + t.Status + (t.Exception != null ? " " + t.Exception.InnerException.Message : "") + ", local copy's program kept: " + (r.build.code == "print('secret')")));
return "started";
