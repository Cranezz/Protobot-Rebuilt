// (Play) The Shop and Inventory of build 177. Temp/locker2.txt: "shop SECTION" (Featured|Themes|Profile|Robot|Skins|Crates)
// / "inv SECTION" (Themes|Profile|Skins|Charms|Effects) / "case ID" (its window) / "select ID" (an inventory tile) / "close"
var cmd = System.IO.File.ReadAllText("Temp/locker2.txt").Trim().Split(' ');
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var screen = UnityEngine.Object.FindAnyObjectByType<Protobot.Online.OnlineScreen>();
if (screen == null || !screen.isActiveAndEnabled || cmd[0] == "shop" || cmd[0] == "inv") {
    Protobot.Online.OnlineLaunch.CloseLaunchWindow();
    Protobot.Online.OnlineWindow.OpenLocker(cmd[0] == "shop");
    screen = UnityEngine.Object.FindAnyObjectByType<Protobot.Online.OnlineScreen>();
}
var t = screen.GetType();
if (cmd[0] == "shop" || cmd[0] == "inv") {
    screen.SetLockerTab(cmd[0] == "shop");
    var field = t.GetField(cmd[0] == "shop" ? "shopSection" : "invSection", flags);
    field.SetValue(screen, System.Enum.Parse(field.FieldType, cmd.Length > 1 ? cmd[1] : (cmd[0] == "shop" ? "Featured" : "Themes")));
    t.GetField("invSelected", flags).SetValue(screen, null);
    screen.Show(Protobot.Online.OnlineScreen.Page.Locker);
    return "ok";
}
if (cmd[0] == "case") {
    var box = System.Linq.Enumerable.First(Protobot.Online.Cosmetics.Cases, c => c.id == cmd[1]);
    t.GetMethod("CaseDetail", flags).Invoke(screen, new object[] { box });
    return "ok";
}
if (cmd[0] == "select") {
    t.GetField("invSelected", flags).SetValue(screen, cmd[1]);
    t.GetMethod("Rebuild", flags).Invoke(screen, null);
    return "ok";
}
if (cmd[0] == "close") { t.GetMethod("CloseCaseWindow", flags).Invoke(screen, null); return "ok"; }
return "?";
