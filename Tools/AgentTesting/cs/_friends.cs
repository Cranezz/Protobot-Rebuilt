// (Play) Build 183 friends screens. Temp/friends.txt: "open" (Multiplayer) / "page Friends|Servers|Account" / "me" (own profile) /
// "state" / "close"
var cmd = System.IO.File.ReadAllText("Temp/friends.txt").Trim().Split(' ');
if (cmd[0] == "open") { Protobot.Online.OnlineLaunch.CloseLaunchWindow(); Protobot.Online.OnlineWindow.Open(); return "open"; }
if (cmd[0] == "page") { Protobot.Online.OnlineWindow.OpenPage((Protobot.Online.OnlineScreen.Page)System.Enum.Parse(typeof(Protobot.Online.OnlineScreen.Page), cmd[1])); return "page " + cmd[1]; }
if (cmd[0] == "me") { Protobot.Online.OnlineWindow.OpenPlayer(Protobot.Online.OnlineServices.PlayerId); return "me"; }
if (cmd[0] == "card") {   // a pretend invite / play card: "card invite|play"
    var card = new Newtonsoft.Json.Linq.JObject { ["id"] = "test" + UnityEngine.Random.Range(0, 99999), ["kind"] = cmd[1], ["from"] = "x", ["name"] = "Test Friend", ["code"] = "ABC123", ["room"] = "Test Friend's room" };
    typeof(Protobot.Online.Friends).GetMethod("Card", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { card });
    return "card " + cmd[1];
}
if (cmd[0] == "close") { Protobot.Online.OnlineWindow.Close(); return "closed"; }
return "loaded " + Protobot.Online.Friends.Loaded + " account " + Protobot.Online.Friends.Account + " friends " + Protobot.Online.Friends.List.Count + " waiting " + Protobot.Online.Friends.Waiting.Count
    + " problem '" + Protobot.Online.Friends.Problem + "' signed in " + Protobot.Online.OnlineServices.SignedIn + " ready " + Protobot.Online.AgeCheck.Ready;
