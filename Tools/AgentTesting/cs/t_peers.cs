// (Play, building together) who's here and where they look/point; Temp/peers.txt "aim" turns our camera to look at the
// first other person's camera from 80" off to its side
var people = Protobot.Online.BuildTogether.People;
var sb = new System.Text.StringBuilder();
foreach (var p in people) sb.Append(p.seat + " " + p.name + " cam " + p.hasCamera + " " + p.camera.ToString("F1") + " pointing " + p.pointing + " " + p.pointer.ToString("F1") + " heard " + (Time.unscaledTime - p.heard).ToString("F1") + "s ago\n");
if (System.IO.File.ReadAllText("Temp/peers.txt").Trim() == "aim") {
    var other = people.FirstOrDefault(p => p.seat != Protobot.Online.BuildTogether.MySeat && p.hasCamera);
    if (other != null) Protobot.PivotCamera.Main.SetTransform(other.camera, new Vector3(20f, 90f, 0f), -80f);
}
return sb.ToString();
