// (Play) Build 183: a profile background on the Profile page. Temp/bannertest.txt: "wear ID" (keeps the old loadout in
// Temp/loadout_keep.txt, owns everything in memory first via _theme.cs "own all") / "restore"
var cmd = System.IO.File.ReadAllText("Temp/bannertest.txt").Trim().Split(' ');
const string key = "V2.Cosmetics.Loadout";
if (cmd[0] == "wear") {
    if (!System.IO.File.Exists("Temp/loadout_keep.txt")) System.IO.File.WriteAllText("Temp/loadout_keep.txt", PlayerPrefs.GetString(key, ""));
    Protobot.Online.Cosmetics.Toggle(Protobot.Online.Cosmetics.Find(cmd[1]));
    Protobot.Online.OnlineLaunch.CloseLaunchWindow();
    Protobot.Online.OnlineWindow.OpenProfile();
    return "wearing " + Protobot.Online.Cosmetics.Equipped(Protobot.Online.Cosmetics.Kind.Banner)?.id;
}
if (cmd[0] == "restore") {
    var old = System.IO.File.ReadAllText("Temp/loadout_keep.txt");
    PlayerPrefs.SetString(key, old); PlayerPrefs.Save();
    System.IO.File.WriteAllText("Temp/loadout_keep.txt", ""); System.IO.File.Move("Temp/loadout_keep.txt", "Temp/loadout_kept_" + System.DateTime.Now.Ticks + ".txt");
    return "restored '" + old + "'";
}
return "?";
