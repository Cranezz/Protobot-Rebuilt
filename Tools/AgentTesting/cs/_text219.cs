// Temp/text219.txt: commands split by ; : open | rect W H | text WORDS|FONT|HEIGHT|BRIDGES | at X Y | stage 0/1 | make | sel | state | fonts | pick TEXT
var T = typeof(Protobot.Polycarb.SheetEditor); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
var log = ""; var at = new Vector2(3f, 2f);
System.Func<object> E = () => T.GetProperty("Instance", F) != null ? T.GetProperty("Instance", F).GetValue(null, null) : T.GetField("Instance", F).GetValue(null);
System.Func<string, object[], object> Call = (n, a) => T.GetMethods(F).First(m => m.Name == n && m.GetParameters().Length == a.Length).Invoke(E(), a);
foreach (var raw in System.IO.File.ReadAllText("Temp/text219.txt").Trim().Split(';')) {
    var c = raw.Trim(); var w = c.Split(' ');
    if (w[0] == "open") { Protobot.Polycarb.SheetEditor.Open(); continue; }
    if (w[0] == "close") { Call("Close", new object[0]); continue; }
    var sk = E() == null ? null : (Protobot.Polycarb.SketchData)T.GetField("sketch", F).GetValue(E());
    if (w[0] == "rect") { Call("AddRectangle", new object[] { Vector2.zero, new Vector2(float.Parse(w[1]), float.Parse(w[2])) }); Call("Changed", new object[] { true }); }
    if (w[0] == "circle") { sk.Add(Protobot.Polycarb.EntityKind.Circle, sk.AddPoint(new Vector2(float.Parse(w[1]), float.Parse(w[2]))).id, 0, 0, 0, 0.09f); Call("Changed", new object[] { true }); }
    if (w[0] == "line") { sk.Add(Protobot.Polycarb.EntityKind.Line, sk.AddPoint(new Vector2(float.Parse(w[1]), float.Parse(w[2]))).id, sk.AddPoint(new Vector2(float.Parse(w[3]), float.Parse(w[4]))).id, 0, 0, 0f); Call("Changed", new object[] { true }); }
    if (w[0] == "at") at = new Vector2(float.Parse(w[1]), float.Parse(w[2]));
    if (w[0] == "text") { var p = c.Substring(5).Split('|'); var t = new Protobot.Polycarb.SketchText { text = p[0], font = p[1], fontName = p[1], height = float.Parse(p[2]), bridges = p[3] == "1" }; string why; var clock = System.Diagnostics.Stopwatch.StartNew(); var made = sk.SetText(t, at, out why); log += "text " + (made == null ? "none" : made.Count + " outlines") + " " + clock.ElapsedMilliseconds + " ms " + why + "; "; Call("Changed", new object[] { true }); Call("Fit", new object[0]); }
    if (w[0] == "sel") { var s = (System.Collections.Generic.List<Protobot.Polycarb.SketchEntity>)T.GetField("selectedEntities", F).GetValue(E()); s.Clear(); s.AddRange(sk.Together(sk.entities.First(e => e.kind == Protobot.Polycarb.EntityKind.Outline))); var tt = T.GetNestedType("Tool", F); Call("SetTool", new object[] { System.Enum.Parse(tt, "Select") }); s.AddRange(sk.Together(sk.entities.First(e => e.kind == Protobot.Polycarb.EntityKind.Outline))); Call("BuildSide", new object[0]); }
    if (w[0] == "tool") { var tt = T.GetNestedType("Tool", F); Call("SetTool", new object[] { System.Enum.Parse(tt, w[1]) }); }
    if (w[0] == "stage") { var tt = T.GetNestedType("Stage", F); Call("SetStage", new object[] { System.Enum.ToObject(tt, int.Parse(w[1])) }); }
    if (w[0] == "make") Call("CreatePiece", new object[0]);
    if (w[0] == "split") { var o = Protobot.PartsManager.FindLoadedObjects().First(x => x.GetComponent<Protobot.SavedObject>().id.StartsWith("POLY-")); Protobot.Polycarb.SheetEditor.Split(Protobot.Custom.CustomParts.Find(o.GetComponent<Protobot.SavedObject>().id), o); }
    if (w[0] == "fonts") { var clock = System.Diagnostics.Stopwatch.StartNew(); var l = Protobot.Polycarb.TrueType.Installed(); log += l.Count + " fonts in " + clock.ElapsedMilliseconds + " ms; "; if (w.Length > 1) Call("PickFont", new object[] { null }); }
    if (w[0] == "state") { var r = (Protobot.Polycarb.Regions)T.GetField("regions", F).GetValue(E()); log += "areas " + r.Areas.Count() + " chosen " + sk.chosen.Count + " open " + sk.OpenEnds().Count + " texts " + sk.texts.Count + " entities " + sk.entities.Count + "; "; }
    if (w[0] == "pieces") log += string.Join(" / ", Protobot.PartsManager.FindLoadedObjects().Where(x => x.GetComponent<Protobot.SavedObject>().id.StartsWith("POLY-")).Select(x => x.GetComponent<Parts_List.PartName>().name + " " + x.transform.position.ToString("F2") + " holes " + x.GetComponentsInChildren<Protobot.HoleCollider>().Length + " size " + x.GetComponent<MeshFilter>().sharedMesh.bounds.size.ToString("F2") + " " + x.GetComponent<Parts_List.PartName>().weightInGrams + " g").ToArray()) + "; ";
}
return log;
