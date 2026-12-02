// (Play, a game running) the camera looks at the first Loader of the game's alliance; or "skip" ends the score reveal
var g = Protobot.Game.SkillsGame.Current;
if (System.IO.File.ReadAllText("Temp/aim.txt").Trim() == "skip") {
    var r = UnityEngine.Object.FindFirstObjectByType<Protobot.Game.ScoreReveal>();
    if (r == null) return "no reveal";
    r.GetType().GetMethod("SkipToEnd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(r, null);
    return "skipped";
}
var w = g.field.LoaderDrop(0, g.Red);
Protobot.PivotCamera.Main.SetTransform(w, new Vector3(25f, 180f, 0f), -60f);
return "aimed at " + w;
