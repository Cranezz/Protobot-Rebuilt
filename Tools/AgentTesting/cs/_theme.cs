// (uses System.Linq)
// (Play) Theme tests. Temp/theme.txt: "use default|dark|light" / "appearance" (Settings at Appearance) / "close"
// (closes dialogs) / "state" (the palette, the rail's width, fonts).
var cmd = System.IO.File.ReadAllText("Temp/theme.txt").Trim().Split(' ');
var theme = System.Type.GetType("Protobot.Interface.Theme, Assembly-CSharp");
var palettes = (System.Array)theme.GetField("BuiltIn").GetValue(null);
if (cmd[0] == "use") {
    foreach (var p in palettes) {
        var id = (string)p.GetType().GetField("id").GetValue(p);
        if (id == cmd[1]) theme.GetMethod("Use").Invoke(null, new[] { p });
    }
    var found = Protobot.Interface.ThemeCatalog.Find(cmd[1]) ?? Protobot.Interface.ThemeCatalog.Find("theme." + cmd[1]);
    if (found != null) Protobot.Interface.Theme.Use(found);
}
else if (cmd[0] == "own") {
    // pretend to own items, in memory only (never saved, never sent): "own theme.aurora avatar.flame ..." / "own all"
    foreach (var id in cmd.Skip(1)) {
        if (id == "all") foreach (var it in Protobot.Online.Cosmetics.All) Protobot.Online.Cosmetics.Owned.Add(it.id);
        else Protobot.Online.Cosmetics.Owned.Add(id);
    }
}
else if (cmd[0] == "wear") {
    // loadout (in memory and PlayerPrefs, like choosing it): "wear avatar.flame"
    var item = Protobot.Online.Cosmetics.Find(cmd[1]);
    if (item != null && Protobot.Online.Cosmetics.Equipped(item.kind) != item) Protobot.Online.Cosmetics.Toggle(item);
}
else if (cmd[0] == "appearance") {
    var sw = System.Type.GetType("Protobot.Interface.SettingsWindow, Assembly-CSharp");
    var sec = System.Enum.Parse(sw.GetNestedType("Section"), cmd.Length > 1 ? cmd[1] : "Appearance");
    sw.GetMethod("Open", new[] { sw.GetNestedType("Section") }).Invoke(null, new[] { sec });
}
else if (cmd[0] == "nointro") {
    var intro = GameObject.Find("Intro");
    if (intro != null) UnityEngine.Object.Destroy(intro);
    Protobot.Online.OnlineLaunch.CloseLaunchWindow();
}
else if (cmd[0] == "menu") {
    // Clicks a top-bar menu by its label (File, Edit, View, Robot, Help).
    foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) {
        var t = b.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (t != null && t.text == cmd[1] && b.GetComponentInParent<Protobot.Interface.TopBar>() != null) { b.onClick.Invoke(); break; }
    }
}
else if (cmd[0] == "home") {
    // the intro off, the home menu left up
    var intro = GameObject.Find("Intro");
    if (intro != null) UnityEngine.Object.Destroy(intro);
}
else if (cmd[0] == "page") {
    // the Multiplayer screen at a page (Servers, Leaderboard, Account, Events, Locker)
    var page = (Protobot.Online.OnlineScreen.Page)System.Enum.Parse(typeof(Protobot.Online.OnlineScreen.Page), cmd[1]);
    Protobot.Online.OnlineLaunch.CloseLaunchWindow();
    Protobot.Online.OnlineWindow.OpenPage(page);
}
else if (cmd[0] == "closemp") {
    Protobot.Online.OnlineWindow.Close();
}
else if (cmd[0] == "close") {
    System.Type.GetType("Protobot.Interface.Dialog, Assembly-CSharp").GetMethod("CloseAll").Invoke(null, null);
}
var cur = theme.GetProperty("Current").GetValue(null);
var reg = (TMPro.TMP_FontAsset)theme.GetField("Regular").GetValue(null);
return "theme " + cur.GetType().GetField("id").GetValue(cur) + " font " + (reg != null ? reg.name : "none");
