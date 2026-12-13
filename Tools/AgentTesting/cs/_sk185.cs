// (Play) Build 185 typed sizes. Temp/sk185.txt: "open" (a new plastic editor) / "where X,Y ..." (screen points of
// sketch points, 1920x1080 top-left) / "state" (tool, typed box, entities and dimensions) / "close".
var cmd = System.IO.File.ReadAllText("Temp/sk185.txt").Trim();
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var ed = Protobot.Polycarb.SheetEditor.Instance;
if (cmd == "open") { Protobot.Online.OnlineLaunch.CloseLaunchWindow(); if (ed != null) ed.Close(); Protobot.Polycarb.SheetEditor.Open(); return "open"; }
if (cmd == "close") { if (ed != null) ed.Close(); return "closed"; }
if (ed == null) return "no editor";
var s = 1080f / Screen.height;
if (cmd.StartsWith("where")) {
    var sb = new System.Text.StringBuilder("screen " + Screen.width + "x" + Screen.height + "\n");
    foreach (var w in cmd.Substring(5).Trim().Split(' ')) {
        var p = w.Split(',');
        var v = Protobot.Polycarb.SheetEditor.SketchToScreen(new Vector2(float.Parse(p[0]), float.Parse(p[1])));
        sb.AppendLine(w + " -> " + (v.x * s).ToString("0") + "," + ((Screen.height - v.y) * s).ToString("0"));
    }
    return sb.ToString();
}
if (cmd == "state") {
    var T = ed.GetType();
    var sketch = T.GetField("sketch", bf).GetValue(ed);
    var ents = (System.Collections.IList)sketch.GetType().GetField("entities").GetValue(sketch);
    var dims = (System.Collections.IList)sketch.GetType().GetField("dimensions").GetValue(sketch);
    var sb = new System.Text.StringBuilder("tool " + T.GetField("tool", bf).GetValue(ed) + " typed [" + Protobot.Polycarb.SheetEditor.TypedState() + "]\n");
    var P = sketch.GetType().GetMethod("P", new[] { typeof(int) });
    foreach (var e in ents) {
        var k = e.GetType().GetField("kind").GetValue(e).ToString();
        var a = (int)e.GetType().GetField("a").GetValue(e); var b = (int)e.GetType().GetField("b").GetValue(e);
        var r = (float)e.GetType().GetField("radius").GetValue(e);
        var line = k + " #" + e.GetType().GetField("id").GetValue(e);
        if (k == "Line") { var pa = (Vector2)P.Invoke(sketch, new object[] { a }); var pb = (Vector2)P.Invoke(sketch, new object[] { b }); line += " " + pa.ToString("F3") + " -> " + pb.ToString("F3") + " len " + Vector2.Distance(pa, pb).ToString("F4") + " angle " + (Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg).ToString("F2"); }
        else if (k == "Circle" || k == "Arc") line += " at " + ((Vector2)P.Invoke(sketch, new object[] { a })).ToString("F3") + " r " + r.ToString("F4");
        if ((bool)e.GetType().GetField("construction").GetValue(e)) line += " (construction)";
        sb.AppendLine(line);
    }
    foreach (var d in dims) sb.AppendLine("dim " + d.GetType().GetField("kind").GetValue(d) + " on #" + d.GetType().GetField("entity").GetValue(d) + " = " + d.GetType().GetField("value").GetValue(d));
    return sb.ToString();
}
return "?";
