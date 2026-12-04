// (Play) CAD import tests. Temp/cad.txt: "bake" | "bakestate" | "recognize PATH [Z|Y|X]" (writes Temp/cad_out.txt) | "state"
// | "place" (adds the last recognition to the build) | "one NAME" (shortlist + fit for bodies whose name contains NAME)
// | "open PATH" (the real import window) | "window" (its text; Temp/cad_out.txt once it's done) | "click NAME" (Add, Up, Cancel).
var cmd = System.IO.File.Exists("Temp/cad.txt") ? System.IO.File.ReadAllText("Temp/cad.txt").Trim() : "state";
var store = UnityEngine.GameObject.Find("CAD Test Store");
if (cmd.StartsWith("open ")) { Protobot.CadImport.CadImporter.Open(cmd.Substring(5).Trim()); return "opened"; }
if (cmd == "window" || cmd.StartsWith("click ")) {
    TMPro.TMP_Text status = null;
    foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(UnityEngine.FindObjectsSortMode.None))
        if ((t.name == "Status" || t.name == "Summary") && (t.text.Contains("pieces") || t.text.Contains("Reading") || t.text.Contains("Recogniz"))) status = t;
    if (status == null) return "no window";
    var root = status.transform;
    UnityEngine.UI.Button[] found = new UnityEngine.UI.Button[0];
    for (var up = 0; up < 8 && root.parent != null; up++) {
        root = root.parent;
        found = root.GetComponentsInChildren<UnityEngine.UI.Button>();
        var hasCancel = false;
        foreach (var x in found) if (x.name == "Cancel") hasCancel = true;
        if (hasCancel) break;
    }
    var names = new System.Collections.Generic.List<string>();
    foreach (var x in found) names.Add(x.name);
    var text = status.text;
    if (cmd.StartsWith("click ")) {
        var name = cmd.Substring(6).Trim();
        foreach (var x in found) if (x.name == name) {
            x.onClick.Invoke();
            return "clicked " + name + (name == "Up" ? ": " + x.GetComponentInChildren<TMPro.TMP_Text>().text : "");
        }
        return "no button " + name + " in " + string.Join(",", names);
    }
    if (names.Contains("Add")) System.IO.File.WriteAllText("Temp/cad_out.txt", text + "\nbuttons " + string.Join(",", names));
    var lines = text.Split('\n');
    return lines[0] + (lines.Length > 1 ? " | " + lines[1] : "") + " | buttons " + string.Join(",", names);
}
if (cmd == "bake") { Protobot.CadImport.PartSignatures.Bake(); return "baking"; }
if (cmd == "bakestate") return (Protobot.CadImport.PartSignatures.Baking ? "baking " : "idle ") + Protobot.CadImport.PartSignatures.Progress + " | entries " + Protobot.CadImport.PartSignatures.All.Count;
if (cmd.StartsWith("recognize ")) {
    var rest = cmd.Substring(10).Trim();
    var up = Protobot.CadImport.CadImporter.Up.Z;
    if (rest.EndsWith(" Y")) { up = Protobot.CadImport.CadImporter.Up.Y; rest = rest.Substring(0, rest.Length - 2); }
    else if (rest.EndsWith(" Z")) rest = rest.Substring(0, rest.Length - 2);
    string error;
    var watch = System.Diagnostics.Stopwatch.StartNew();
    var bodies = Protobot.CadImport.CadImporter.Read(rest, up, out error);
    if (bodies == null) return "error " + error;
    var matches = Protobot.CadImport.Recognizer.Recognize(bodies, null);
    var ms = watch.ElapsedMilliseconds;
    Protobot.CadImport.CadTest.last = matches;
    var sb = new System.Text.StringBuilder();
    sb.AppendLine(Protobot.CadImport.CadImporter.Summary(matches, bodies.Count));
    sb.AppendLine("time " + ms + " ms: " + string.Join(", ", System.Linq.Enumerable.Select(Protobot.CadImport.Recognizer.Times, kv => kv.Key + " " + kv.Value)));
    foreach (var m in matches) sb.AppendLine((m.id ?? "-") + " | fit " + (m.id == null ? "-" : m.fit.ToString("0.0000")) + " | diff " + m.shapeDifference.ToString("0.000") + " | " + m.Names + " | " + (m.id == null ? m.bodies[0].shape.ToString() : ""));
    System.IO.File.WriteAllText("Temp/cad_out.txt", sb.ToString());
    return "recognized " + matches.Count + " in " + ms + " ms";
}
if (cmd == "debug on" || cmd == "debug off") { Protobot.CadImport.Recognizer.Debugging = cmd == "debug on"; Protobot.CadImport.Recognizer.Forget(); return cmd; }
if (cmd == "cuttest") {
    // Cut channels/shafts with the saw's code, read them back as CAD bodies, recognize them.
    var specs = new[] {
        ("CCHL-1x2-20", new UnityEngine.Vector3(0f, 0f, 2.3f), new UnityEngine.Vector3(0f, 0f, -1f)),
        ("CCHL-1x2-20", new UnityEngine.Vector3(0f, 0f, 1.9f), UnityEngine.Quaternion.AngleAxis(20f, UnityEngine.Vector3.up) * new UnityEngine.Vector3(0f, 0f, -1f)),
        ("ANGL-2x2-25", new UnityEngine.Vector3(0f, 0f, 0f), new UnityEngine.Vector3(0f, 0f, 0f)),
        ("SHFT-High Strength-6", new UnityEngine.Vector3(0f, 0f, 0.7f), new UnityEngine.Vector3(0f, 0f, -1f)),
    };
    var bodies = new System.Collections.Generic.List<Protobot.CadImport.CadBody>();
    var truth = new System.Text.StringBuilder();
    var k = 0;
    foreach (var spec in specs) {
        var place = new UnityEngine.Vector3(30f + 6f * k, 4f, 10f);
        var turn = UnityEngine.Quaternion.Euler(10f * k, 37f * k, 5f);
        var part = Protobot.PartsManager.GeneratePart(spec.Item1, place, turn);
        var t = part.transform;
        if (spec.Item3 != UnityEngine.Vector3.zero) {
            // the cut plane relative to the mesh's middle, in mesh space
            var mesh = part.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
            var size = mesh.bounds.size;
            // turn the spec's z onto the mesh's longest axis
            var to = size.x >= size.y && size.x >= size.z ? UnityEngine.Quaternion.FromToRotation(UnityEngine.Vector3.forward, UnityEngine.Vector3.right)
                   : size.y >= size.z ? UnityEngine.Quaternion.FromToRotation(UnityEngine.Vector3.forward, UnityEngine.Vector3.up) : UnityEngine.Quaternion.identity;
            var c = mesh.bounds.center + to * spec.Item2;
            var ok = Protobot.Tools.PartCutting.Cut(part, c, to * spec.Item3);
            truth.Append("cut " + ok + " at " + (t.TransformPoint(c)) + " keep " + (t.TransformDirection(to * spec.Item3)) + " | ");
        }
        var verts = new System.Collections.Generic.List<UnityEngine.Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        Protobot.CadImport.PartSignatures.Measure(part, verts, tris);
        var body = new Protobot.CadImport.CadBody { name = "Test/" + spec.Item1 + " cut " + k };
        foreach (var v in verts) body.vertices.Add(t.rotation * v + t.position);
        body.triangles.AddRange(tris);
        bodies.Add(body);
        truth.AppendLine(spec.Item1 + " at " + place + " turn " + turn.eulerAngles);
        UnityEngine.Object.DestroyImmediate(part);
        k++;
    }
    var found = Protobot.CadImport.Recognizer.Recognize(bodies, null);
    Protobot.CadImport.CadTest.last = found;
    var outText = new System.Text.StringBuilder(truth.ToString());
    foreach (var m in found) {
        outText.AppendLine((m.id ?? "-") + " fit " + m.fit.ToString("0.0000") + " at " + m.position + " turn " + m.rotation.eulerAngles + " | " + m.why + " | " + m.Names);
        foreach (var c in m.cuts) outText.AppendLine("   cut at " + c.point + " keep " + c.normal);
    }
    System.IO.File.WriteAllText("Temp/cad_out.txt", outText.ToString());
    return "done " + found.Count;
}
if (cmd.StartsWith("import ")) {
    // A file with mates (or plain, as modelled): read, recognize, place, join; what each part got.
    var rest = cmd.Substring(7).Trim();
    var up = Protobot.CadImport.CadImporter.Up.Z;
    if (rest.EndsWith(" Y")) { up = Protobot.CadImport.CadImporter.Up.Y; rest = rest.Substring(0, rest.Length - 2); }
    else if (rest.EndsWith(" Z")) rest = rest.Substring(0, rest.Length - 2);
    string error;
    var watch = System.Diagnostics.Stopwatch.StartNew();
    var bodies = Protobot.CadImport.CadImporter.Read(rest, up, out error, out var extras);
    if (bodies == null) return "error " + error;
    var matches = Protobot.CadImport.Recognizer.Recognize(bodies, null);
    if (cmd.Substring(7).Trim().EndsWith(" Z") && extras.up != Protobot.CadImport.CadImporter.Up.Z) Protobot.CadImport.CadImporter.Reorient(bodies, matches, extras.up, Protobot.CadImport.CadImporter.Up.Z, extras.mates);
    var placed = Protobot.CadImport.CadImporter.Place(matches, "test", Protobot.CadImport.CadImporter.Joining.AsModelled, extras);
    var sb = new System.Text.StringBuilder();
    sb.AppendLine("parts " + placed.parts.Count + " (" + placed.recognized + " VEX, " + placed.custom + " custom), screws " + placed.screws + ", pivots " + placed.pivots + ", axles " + placed.axles + ", held " + placed.held + ", slides " + placed.slides + " in " + watch.ElapsedMilliseconds + " ms");
    sb.AppendLine("mates " + extras.mates.Count + ", grounded " + string.Join(",", extras.grounded) + ", groups " + extras.groups.Count);
    foreach (var pair in Protobot.CadImport.MateSolver.Pairs(extras.mates)) sb.AppendLine("pair " + pair);
    foreach (var n in placed.notes) sb.AppendLine("note " + n);
    foreach (var part in placed.parts) {
        var so = part.GetComponent<Protobot.SavedObject>();
        sb.AppendLine("  " + part.name + " uid " + (so == null ? 0 : so.uid) + " held " + Protobot.Motion.Dynamics.Token(part, "held") + " kept " + Protobot.Motion.Dynamics.Token(part, "kept") + " joint " + Protobot.Motion.Dynamics.Token(part, "joint") + " pin " + Protobot.Motion.Dynamics.Token(part, "cadpin") + " at " + part.transform.position.ToString("F2"));
    }
    System.IO.File.WriteAllText("Temp/cad_out.txt", sb.ToString());
    return "imported";
}
if (cmd == "linkage") {
    var all = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None), so => so.gameObject));
    var mech = Protobot.Motion.Linkage.Analyze(all);
    var sb = new System.Text.StringBuilder(); sb.AppendLine("bodies " + mech.bodies.Count + " pins " + mech.pins.Count);
    foreach (var b in mech.bodies) sb.AppendLine("body: " + string.Join(", ", System.Linq.Enumerable.Select(b.objects, o => o.name)) + (b.grounded ? " (grounded)" : ""));
    var rotors = Protobot.Motion.GearTrain.Rotors();
    sb.AppendLine("rotors " + rotors.Count);
    foreach (var ro in rotors) sb.AppendLine("rotor " + ro.Name + " at " + ro.start.ToString("F2") + ": turns " + ro.parts.Count + " parts, bearings " + ro.bearings.Count + ", motors " + ro.motors.Count + (ro.fixedToFrame ? " (fixed to frame!)" : ""));
    foreach (var pin in mech.pins) sb.AppendLine("pin " + pin.a.objects[0].name + " / " + pin.b.objects[0].name + " at " + pin.point.ToString("F2") + " along " + pin.axis.ToString("F2"));
    System.IO.File.WriteAllText("Temp/cad_out.txt", sb.ToString());
    return "linkage";
}
if (cmd == "clear") {
    foreach (var so in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) UnityEngine.Object.Destroy(so.gameObject);
    System.IO.File.WriteAllText("Temp/cad_out.txt", "cleared");
    return "cleared";
}
if (cmd == "sources" || cmd.StartsWith("sclick ")) {
    if (cmd == "sources") Protobot.CadImport.CadSources.Open();
    UnityEngine.Transform ways = null;
    foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.RectTransform>(UnityEngine.FindObjectsSortMode.None)) if (r.name == "Ways") ways = r;
    if (ways == null) return "no chooser";
    var sb = new System.Text.StringBuilder();
    foreach (var t in ways.GetComponentsInChildren<TMPro.TMP_Text>()) sb.AppendLine(t.name + ": " + t.text + " [" + t.rectTransform.rect.size + "]");
    if (cmd.StartsWith("sclick ")) {
        var label = cmd.Substring(7).Trim();
        foreach (var b in ways.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == label) { b.onClick.Invoke(); return "clicked " + label; }
        return "no button " + label;
    }
    System.IO.File.WriteAllText("Temp/cad_out.txt", sb.ToString());
    return "chooser";
}
if (cmd.StartsWith("fusiontest ")) {
    Protobot.CadImport.CadSources.TestScriptsFolder = cmd.Substring(11).Trim();
    var ok = Protobot.CadImport.CadSources.SetUpFusion(out var err);
    return "setup " + ok + " " + err + " | set up now " + Protobot.CadImport.CadSources.FusionSetUp + " | export folder " + Protobot.CadImport.CadSources.ExportFolder;
}
if (cmd.StartsWith("readasm ")) { Protobot.CadImport.CadSources.ReadAssembly(cmd.Substring(8).Trim()); return "reading"; }
if (cmd == "dialogs") {
    var sb = new System.Text.StringBuilder();
    foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(UnityEngine.FindObjectsSortMode.None)) {
        sb.Append("[" + d.name + "] ");
        foreach (var t in d.GetComponentsInChildren<TMPro.TMP_Text>()) if (t.name == "Status" || t.name == "Text") sb.Append(t.text.Replace((char)10, '/') + " ");
        sb.AppendLine();
    }
    return sb.Length == 0 ? "none" : sb.ToString();
}
if (cmd == "place") {
    var placed = Protobot.CadImport.CadImporter.Place(Protobot.CadImport.CadTest.last, "test");
    return "placed " + placed.parts.Count + " (" + placed.recognized + " VEX, " + placed.custom + " custom)";
}
return "state: last " + (Protobot.CadImport.CadTest.last == null ? 0 : Protobot.CadImport.CadTest.last.Count);
