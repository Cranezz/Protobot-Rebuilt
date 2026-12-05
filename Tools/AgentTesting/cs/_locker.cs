// Phase C test (Temp/locker.txt): "page" (Multiplayer > Locker) / "tab cases|hat|aura|trail|glow" / "open gear|hat" (the
// page's Open: the server rolls, the strip spins) / "wear ID" / "state" / "shot NAME" / "closedialogs" / "close".
var line = System.IO.File.ReadAllText("Temp/locker.txt").Trim();
var cmd = line.Split(' ')[0];
var arg = line.Length > cmd.Length ? line.Substring(cmd.Length + 1) : "";
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var screen = UnityEngine.Object.FindAnyObjectByType<Protobot.Online.OnlineScreen>();
if (cmd == "page") {
    if (screen == null) { Protobot.Online.OnlineWindow.Open(); screen = UnityEngine.Object.FindAnyObjectByType<Protobot.Online.OnlineScreen>(); }
    if (screen == null) return "no screen";
    screen.Show(Protobot.Online.OnlineScreen.Page.Locker);
    return "locker";
}
if (cmd == "tab") {
    var f = typeof(Protobot.Online.OnlineScreen).GetField("lockerTab", flags);
    var names = new[] { "cases", "hat", "aura", "trail", "glow" };
    f.SetValue(screen, System.Enum.ToObject(f.FieldType, System.Array.IndexOf(names, arg)));
    typeof(Protobot.Online.OnlineScreen).GetMethod("Rebuild", flags).Invoke(screen, null);
    return "tab " + arg;
}
if (cmd == "open") {
    var box = System.Linq.Enumerable.First(Protobot.Online.Cosmetics.Cases, c => c.id == arg);
    typeof(Protobot.Online.OnlineScreen).GetMethod("OpenCase", flags).Invoke(screen, new object[] { box });
    return "opening " + box.name;
}
if (cmd == "wear") { Protobot.Online.Cosmetics.Toggle(Protobot.Online.Cosmetics.Find(arg)); if (screen != null) typeof(Protobot.Online.OnlineScreen).GetMethod("Rebuild", flags).Invoke(screen, null); return "loadout " + Protobot.Online.Cosmetics.Loadout; }
if (cmd == "state") {
    var rigs = string.Join(",", System.Linq.Enumerable.Select(Protobot.Online.CosmeticRig.Rigs.Keys, k => k.ToString()));
    var words = UnityEngine.GameObject.Find("Words");
    return "gears " + Protobot.Online.Cosmetics.Gears + " loaded " + Protobot.Online.Cosmetics.Loaded + " owned [" + string.Join(",", Protobot.Online.Cosmetics.Owned) + "] loadout [" + Protobot.Online.Cosmetics.Loadout + "] rigs [" + rigs + "] dialogs " + Protobot.Interface.Dialog.OpenCount
        + (words != null ? " reveal: " + words.GetComponent<TMPro.TextMeshProUGUI>().text : "");
}
if (cmd == "shot") { UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + arg + ".png")); return "ok"; }
if (cmd == "closedialogs") { Protobot.Interface.Dialog.CloseAll(); return "closed"; }
if (cmd == "close") { Protobot.Online.OnlineWindow.Close(); return "closed"; }
return "?";
