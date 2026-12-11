// (Play) Temp/play.txt: "open N" (0 Driver skills, 1 Programming, 2 Match, 3 Replays) / "close".
var c = System.IO.File.ReadAllText("Temp/play.txt").Trim().Split(' ');
Protobot.Online.OnlineLaunch.CloseLaunchWindow();
Protobot.Game.PlayPage.Close();
if (c[0] == "open") {
    PlayerPrefs.SetInt("V2.Play.Section", int.Parse(c[1]));
    Protobot.Game.PlayPage.Open();
    return "open " + Protobot.Game.PlayPage.IsOpen;
}
return "closed";
