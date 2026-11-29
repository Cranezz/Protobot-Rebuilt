// Temp/flapchains.txt = "list" | "set I SPACING LEN" (flaps on chain I) | "look I NAME" (camera on chain I, picture)
var a = System.IO.File.ReadAllText("Temp/flapchains.txt").Trim().Split(' ');
var ci = System.Globalization.CultureInfo.InvariantCulture;
var list = Protobot.Motion.ChainLoop.All.Where(c => c != null && !Protobot.Extensions.IsDeleted(c.gameObject)).OrderBy(c => c.transform.position.x).ThenBy(c => c.transform.position.z).ToList();
var o = new System.Text.StringBuilder();
if (a[0] == "list") { for (var i = 0; i < list.Count; i++) { var c = list[i]; var b = c.GetComponent<Collider>().bounds; o.Append(i + " " + c.family.key + " " + c.style + " links " + c.Links.Count + " at " + b.center.ToString("F1") + " size " + b.size.ToString("F1") + " normal " + c.Normal.ToString("F2") + " flaps " + c.Links.Count(l => l.Find("Flap") != null) + "\n"); } return o.ToString(); }
if (a[0] == "set") { var c = list[int.Parse(a[1])]; c.SetFlaps(float.Parse(a[2], ci), float.Parse(a[3], ci), null); return c.GetComponent<Parts_List.PartName>().name + " every " + c.FlapEvery + " " + (c.FlapTie == null ? "none" : c.FlapTie.name); }
if (a[0] == "look") {
    var c = list[int.Parse(a[1])]; var b = c.GetComponent<Collider>().bounds;
    var n = c.Normal; var yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg + 30f;
    Protobot.PivotCamera.Main.SetTransform(b.center, new Vector3(25f, yaw, 0f), -(b.size.magnitude * 0.9f + 3f));
    UnityEditor.EditorApplication.isPaused = false;
    UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + a[2] + ".png"));
    return "shot";
}
return "?";
