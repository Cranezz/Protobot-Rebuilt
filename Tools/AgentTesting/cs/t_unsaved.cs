// (Play, a build open) build 214: what counts as unsaved. Temp/unsaved.txt, a command a line: "check" (unsaved? settling? ms a look),
// "why" (what differs from what counts as saved), "color" / "multi" / "drill" / "turns" / "insert" / "inscolor" / "port" / "plate" (one edit of
// that kind, the tools' own way, on the first part that takes it), "undo", "redo", "save", "press" (as if a key was pressed).
var o = new System.Text.StringBuilder(); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var m = UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>(); var MT = typeof(Protobot.Builds.BuildsManager);
System.Func<string, object> G = n => { var f = MT.GetField(n, BF); return f == null ? "-" : f.GetValue(m); };
foreach (var raw in System.IO.File.ReadAllLines("Temp/unsaved.txt")) {
    var c = raw.Trim(); if (c == "") continue; o.Append(c + ": ");
    var parts = Protobot.PartsManager.FindLoadedObjects();
    if (c == "check") { var w = System.Diagnostics.Stopwatch.StartNew(); var u = false; for (var i = 0; i < 10; i++) u = m.HasUnsavedChanges(); o.Append((u ? "UNSAVED" : "saved") + " settling " + G("settling") + " " + (w.Elapsed.TotalMilliseconds / 10).ToString("F1") + " ms"); }
    if (c == "why") {
        var s = (Protobot.Builds.BuildData)G("savedBuildData"); var n = Protobot.Builds.SceneBuild.ToBuildData(); var k = 0;
        o.Append("parts " + s.parts.Length + "/" + n.parts.Length + " from scene " + s.fromScene + (s.drive != n.drive ? " drive" : "") + (s.controller != n.controller ? " controller" : "") + (s.code != n.code ? " code" : "") + (s.versions != n.versions ? " versions" : ""));
        if (s.fromScene) foreach (var p in n.parts) { Protobot.Builds.ObjectData q; if (!s.ByUid.TryGetValue(p.uid, out q)) { o.Append("\n   new " + p.partId); continue; }
            if (p.Equals(q) && p.SameLook(q)) continue; if (k++ > 5) break; o.Append("\n   " + p.partId + (p.Equals(q) ? "" : " moved " + (p.GetPos() - q.GetPos()).ToString("F5") + " turned " + Quaternion.Angle(p.GetRot(), q.GetRot()).ToString("F4")) + (p.states == q.states ? "" : " [" + q.states + "] -> [" + p.states + "]") + (p.colors == q.colors ? "" : " colors " + q.colors + " -> " + p.colors) + " " + q.rColor + "/" + p.rColor); }
    }
    if (c == "color" || c == "multi") foreach (var p in parts) { var r = p.GetComponent<Renderer>(); if (r == null || (r.sharedMaterials.Length > 1) != (c == "multi") || p.name.StartsWith("String")) continue;
        var T = typeof(Protobot.Tools.PartSaw).Assembly.GetType("Protobot.Tools.PaintTool") ?? typeof(Protobot.Tools.PartSaw).Assembly.GetTypes().First(t => t.Name == "PaintTool");
        T.GetMethod("Paint", BF, null, new[] { typeof(Renderer), typeof(int), typeof(Color) }, null).Invoke(null, new object[] { r, r.sharedMaterials.Length - 1, new Color(0.8f, 0.1f, 0.6f) }); o.Append("painted " + p.name); break; }
    if (c == "drill") foreach (var p in parts) { if (!Protobot.Tools.PartDrilling.IsDrillable(p) || Protobot.Tools.PartDrilling.Holes(p).Count < 3) continue;
        var before = new Protobot.Tools.DrillElement(p); if (!Protobot.Tools.PartDrilling.Drill(p, 1, 0.25f)) continue; Protobot.Tools.PartDrilling.Record(p.GetComponent<Protobot.SavedObject>(), 1, 0.25f); Protobot.StateSystems.StateSystem.AddElement(before);
        Protobot.StateSystems.StateSystem.AddState(new Protobot.Tools.DrillElement(p)); o.Append("drilled " + p.name); break; }
    if (c == "turns") foreach (var l in Protobot.Motion.StringLine.All) { if (l == null || !l.nodes.Any(n => n.spool)) continue; typeof(Protobot.Motion.StringEditor).GetMethod("Change", BF).Invoke(null, new object[] { l, (System.Action)(() => l.turns += l.turns > 2f ? -1f : 1f) }); o.Append("turns " + l.turns); break; }
    if (c == "insert" || c == "inscolor") foreach (var p in parts) { if (!Protobot.Motion.Inserts.Offered(p) || !Protobot.Motion.Inserts.Shows(p) || (c == "inscolor" && !Protobot.Motion.Inserts.IsPlastic(p))) continue; var one = new List<GameObject>(); one.Add(p);
        if (c == "insert") Protobot.Motion.Inserts.Set(one, Protobot.Motion.Inserts.KindOf(p) == Protobot.Motion.Inserts.Kind.None ? Protobot.Motion.Inserts.Kind.PlasticSquare : Protobot.Motion.Inserts.Kind.None); else Protobot.Motion.Inserts.SetColor(one, "2255CC"); o.Append(p.name); break; }
    if (c == "port") { foreach (var d in Protobot.Devices.V5Brain.Devices) if (d.part != null && !d.wired && !d.threeWire) { o.Append(d.Name + " " + (Protobot.Devices.V5Brain.SetPort(d, d.port == 19 ? 18 : 19) ?? "moved")); break; } }
    if (c == "devices") o.Append(Protobot.Devices.V5Brain.Devices.Count() + " devices");
    if (c == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); DG.Tweening.DOTween.CompleteAll(); }
    if (c == "redo") { Protobot.StateSystems.StateSystem.instance.Redo(); DG.Tweening.DOTween.CompleteAll(); }
    if (c == "save") m.SaveQuietly();
    if (c == "press") { MT.GetField("pressed", BF).SetValue(m, true); }
    o.Append("\n");
}
return o.ToString();
