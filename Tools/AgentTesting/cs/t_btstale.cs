// (Play) Temp/btstale.txt: "share" (BuildTogether.Share, result in PlayerPrefs t_btstale), "drop" (ends it here without
// leaving the session, as a dropped connection did), "state" (our session + the service's registered sessions)
var cmd = System.IO.File.ReadAllText("Temp/btstale.txt").Trim();
var bt = Protobot.Online.BuildTogether.Current;
System.Func<string> State = () => {
    var s = "active " + Protobot.Online.BuildTogether.Active + " result '" + PlayerPrefs.GetString("t_btstale", "") + "'";
    var svc = Unity.Services.Multiplayer.MultiplayerService.Instance;
    if (svc != null) foreach (var kv in svc.Sessions) s += "\n  registered " + kv.Key + " " + kv.Value.Id + " state " + kv.Value.State + " host " + kv.Value.IsHost + " code " + kv.Value.Code;
    return s;
};
if (cmd == "share") {
    PlayerPrefs.SetString("t_btstale", "waiting");
    Protobot.Online.BuildTogether.Share().ContinueWith(t => PlayerPrefs.SetString("t_btstale", t.Result ?? "shared ok"), System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
    return "sharing";
}
if (cmd == "drop") {
    if (bt == null) return "nothing";
    typeof(Protobot.Online.BuildTogether).GetMethod("Stop", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(bt, null);
    return "dropped here only\n" + State();
}
if (cmd == "netdown") {
    // the host's app gone as far as the joiner can tell: its connection drops, its lobby stays (not deleted)
    if (bt != null) typeof(Protobot.Online.BuildTogether).GetMethod("Stop", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(bt, null);
    Unity.Netcode.NetworkManager.Singleton?.Shutdown();
    return "network down; " + State();
}
return State();
