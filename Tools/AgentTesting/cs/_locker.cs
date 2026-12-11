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
if (cmd == "show") { screen.Show((Protobot.Online.OnlineScreen.Page)System.Enum.Parse(typeof(Protobot.Online.OnlineScreen.Page), arg)); return "page " + arg; }
if (cmd == "tab") {
    var f = typeof(Protobot.Online.OnlineScreen).GetField("lockerTab", flags);
    var names = new[] { "cases", "hat", "aura", "trail", "glow", "neon", "finish", "plate", "charm" };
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
if (cmd == "fake") {   // "fake CASE ITEM [dup]": plays the opening for that item without the server (for pictures)
    var w = arg.Split(' ');
    var box = System.Linq.Enumerable.First(Protobot.Online.Cosmetics.Cases, c => c.id == w[0]);
    var track = w.Length > 2 && w[2].StartsWith("track:");   // "fake CASE CHARM track:STAT": it came as a stat tracker (build 182)
    var dup = w.Length > 2 && w[2] == "dup";
    var opened = new Protobot.Online.Cosmetics.Opened { item = Protobot.Online.Cosmetics.Find(w[1]), duplicate = dup, refund = dup ? 120 : 0, count = 3 };
    if (track) opened.tracker = new Protobot.Online.Cosmetics.Tracker { id = "tfake", charm = w[1], stat = w[2].Substring(6), n = 0 };
    if (w.Length > 2 && !dup && !track) {   // "fake CRATE ID ID ID...": a crate's items
        opened.items = new System.Collections.Generic.List<Protobot.Online.Cosmetics.Opened>();
        for (var i = 1; i < w.Length; i++) opened.items.Add(new Protobot.Online.Cosmetics.Opened { item = Protobot.Online.Cosmetics.Find(w[i]), count = 4 });
    }
    var e = (System.Collections.IEnumerator)typeof(Protobot.Online.OnlineScreen).GetMethod("Reveal", flags).Invoke(screen, new object[] { box, opened });
    screen.StartCoroutine(e);
    return "revealing " + opened.item.name;
}
if (cmd == "record") { var w = arg.Split(' '); Protobot.Builds.FrameRecorder.Record("C:/Dev/ProtobotRebuiltV2/Video/shots/" + w[0], float.Parse(w[1], System.Globalization.CultureInfo.InvariantCulture)); return "recording"; }
if (cmd == "frame") return "frame " + Protobot.Builds.FrameRecorder.Frame;
if (cmd == "wearset") { foreach (var id in arg.Split(' ')) { var it = Protobot.Online.Cosmetics.Find(id); if (it != null && Protobot.Online.Cosmetics.Equipped(it.kind)?.id != id) Protobot.Online.Cosmetics.Toggle(it); } if (screen != null) typeof(Protobot.Online.OnlineScreen).GetMethod("Rebuild", flags).Invoke(screen, null); return "loadout " + Protobot.Online.Cosmetics.Loadout; }
if (cmd == "done") {
    var root = UnityEngine.GameObject.Find("Case Opening");
    if (root == null) return "no opening";
    foreach (var b in root.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == "Done") { b.onClick.Invoke(); return "done"; }
    return "no Done button yet";
}
if (cmd == "shot") { UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + arg + ".png")); return "ok"; }
if (cmd == "scroll") { foreach (var sr in screen.GetComponentsInChildren<UnityEngine.UI.ScrollRect>()) sr.verticalNormalizedPosition = float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture); return "scrolled"; }
if (cmd == "closedialogs") { Protobot.Interface.Dialog.CloseAll(); return "closed"; }
if (cmd == "close") { Protobot.Online.OnlineWindow.Close(); return "closed"; }
return "?";
