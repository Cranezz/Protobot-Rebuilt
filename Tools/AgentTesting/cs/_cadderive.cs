// (Play) A mated test file from a plain one: Temp/cadderive.txt
//   "guess PATH"      import PATH (a .pbcad) with screws guessed from its holes (then wait ~45 s for the screws to connect)
//   "derive PATH OUT" write OUT = PATH with mates as a team would make them in SOLIDWORKS, read off the guessed build:
//                     a revolute mate at every joint screw and between every turning shaft's parts and what it turns in,
//                     a fixed mate between every other two touching parts; no grounded parts or groups. The guessed
//                     screws, nuts and axles aren't in the file (only the CAD's own parts).
//   "clear"           remove every part
var cmd = System.IO.File.ReadAllText("Temp/cadderive.txt").Trim();
var Ci = System.Globalization.CultureInfo.InvariantCulture;
if (cmd == "clear") {
    foreach (var so in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) UnityEngine.Object.Destroy(so.gameObject);
    return "cleared";
}
if (cmd.StartsWith("guess ")) {
    var path = cmd.Substring(6).Trim();
    string err;
    Protobot.CadImport.CadImporter.Extras ex;
    var bodies = Protobot.CadImport.CadImporter.Read(path, Protobot.CadImport.CadImporter.Up.Y, out err, out ex);
    if (bodies == null) return "error " + err;
    var matches = Protobot.CadImport.Recognizer.Recognize(bodies, null);
    var placed = Protobot.CadImport.CadImporter.Place(matches, "test", Protobot.CadImport.CadImporter.Joining.Guess, null);
    return "placed " + placed.parts.Count + " screws " + placed.screws + " pivots " + placed.pivots;
}
if (cmd.StartsWith("derive ")) {
    var args = cmd.Substring(7).Trim().Split('|');
    var path = args[0].Trim();
    var output = args[1].Trim();
    string err;
    Protobot.CadImport.CadImporter.Extras ex;
    var bodies = Protobot.CadImport.CadImporter.Read(path, Protobot.CadImport.CadImporter.Up.Y, out err, out ex);
    var contents = Protobot.CadImport.CadAssembly.Read(path);
    // build frame -> the file's frame, from one part's vertices in both
    var orig = contents.parts[0].Item3;
    var built = bodies.First(b => b.key == contents.parts[0].Item1).vertices;
    int i1 = orig.Count / 3, i2 = 2 * orig.Count / 3, i3 = orig.Count - 1;
    var B = new UnityEngine.Matrix4x4(); var O = new UnityEngine.Matrix4x4();
    B.SetColumn(0, built[i1] - built[0]); B.SetColumn(1, built[i2] - built[0]); B.SetColumn(2, built[i3] - built[0]); B.SetColumn(3, new UnityEngine.Vector4(0, 0, 0, 1));
    O.SetColumn(0, orig[i1] - orig[0]); O.SetColumn(1, orig[i2] - orig[0]); O.SetColumn(2, orig[i3] - orig[0]); O.SetColumn(3, new UnityEngine.Vector4(0, 0, 0, 1));
    var A = O * B.inverse;
    System.Func<UnityEngine.Vector3, UnityEngine.Vector3> ToFile = p => A.MultiplyVector(p - built[0]) + orig[0];
    System.Func<UnityEngine.Vector3, UnityEngine.Vector3> DirToFile = d => A.MultiplyVector(d).normalized;
    var check = (ToFile(built[5]) - orig[5]).magnitude;

    // placed parts -> file part keys (nearest middle)
    var centers = new System.Collections.Generic.Dictionary<string, UnityEngine.Bounds>();
    foreach (var b in bodies) {
        var bb = new UnityEngine.Bounds(b.vertices[0], UnityEngine.Vector3.zero);
        foreach (var v in b.vertices) bb.Encapsulate(v);
        centers[b.key] = bb;
    }
    var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None).Select(s => s.gameObject).ToList();
    var keyOf = new System.Collections.Generic.Dictionary<UnityEngine.GameObject, string>();
    var taken = new System.Collections.Generic.HashSet<string>();
    foreach (var part in all) {
        var r = part.GetComponent<UnityEngine.Renderer>();
        if (r == null) continue;
        var c = r.bounds.center;
        string best = null; float bestD = 0.35f;
        foreach (var kv in centers) {
            var d = (kv.Value.center - c).magnitude + 0.5f * (kv.Value.size - r.bounds.size).magnitude;
            if (d < bestD && !taken.Contains(kv.Key)) { bestD = d; best = kv.Key; }
        }
        if (best != null) { keyOf[part] = best; taken.Add(best); }
    }
    var mates = new Newtonsoft.Json.Linq.JArray();
    var pairs = new System.Collections.Generic.HashSet<string>();
    var n = 0;
    System.Func<UnityEngine.Vector3, Newtonsoft.Json.Linq.JArray> Arr = v => new Newtonsoft.Json.Linq.JArray(v.x, v.y, v.z);
    System.Action<string, string, string, UnityEngine.Vector3, UnityEngine.Vector3> Add = (type, ka, kb, o, d) => {
        if (ka == null || kb == null || ka == kb) return;
        var pk = string.CompareOrdinal(ka, kb) < 0 ? ka + "|" + kb : kb + "|" + ka;
        if (pairs.Contains(pk)) return;
        pairs.Add(pk);
        var m = new Newtonsoft.Json.Linq.JObject();
        m["type"] = type; m["name"] = type + (++n); m["a"] = ka; m["b"] = kb; m["suppressed"] = false; m["lockRotation"] = false;
        m["o"] = Arr(ToFile(o)); m["d"] = Arr(DirToFile(d)); m["d2"] = new Newtonsoft.Json.Linq.JArray(); m["e"] = new Newtonsoft.Json.Linq.JArray();
        mates.Add(m);
    };
    System.Func<UnityEngine.GameObject, string> K = p => p != null && keyOf.ContainsKey(p) ? keyOf[p] : null;
    var sb = new System.Text.StringBuilder();
    // turning shafts: what turns with it vs what it turns in (and its motors)
    var turnsWith = new System.Collections.Generic.Dictionary<string, int>();
    var rotors = Protobot.Motion.GearTrain.Rotors();
    var ri = 0;
    foreach (var rotor in rotors) {
        var mine = rotor.parts.Select(K).Where(k => k != null).Distinct().ToList();
        var holders = rotor.bearings.Select(b => K(b.part)).Concat(rotor.motors.Select(m => K(m.gameObject))).Where(k => k != null && !mine.Contains(k)).Distinct().ToList();
        if (mine.Count == 0 || holders.Count == 0) continue;
        foreach (var k in mine) turnsWith[k] = ri;
        foreach (var h in holders) Add("revolute", mine[0], h, rotor.start, rotor.axis);
        for (var j = 1; j < mine.Count; j++) Add("rigid", mine[0], mine[j], rotor.start, rotor.axis);
        sb.AppendLine("rotor " + ri + ": turns " + string.Join(",", mine) + " in " + string.Join(",", holders));
        ri++;
    }
    // joint screws
    var mech = Protobot.Motion.Linkage.Analyze(all);
    foreach (var pin in mech.pins) {
        System.Func<Protobot.Motion.Linkage.Body, string> Near = body => {
            string best = null; float bd = 1e9f;
            foreach (var o in body.objects) {
                var k = K(o);
                if (k == null) continue;
                var d = (centers[k].ClosestPoint(pin.point) - pin.point).magnitude;
                if (d < bd) { bd = d; best = k; }
            }
            return best;
        };
        var ka = Near(pin.a); var kb = Near(pin.b);
        Add("revolute", ka, kb, pin.point, pin.axis);
        sb.AppendLine("pin " + ka + " / " + kb + " at " + pin.point.ToString("F2"));
    }
    // every other two touching parts: fixed (except across a turning shaft)
    var touching = Protobot.CadImport.CadContacts.Touching(bodies, b => b.key);
    var bodyOfKey = new System.Collections.Generic.Dictionary<string, Protobot.Motion.Linkage.Body>();
    foreach (var kv in keyOf) if (mech.bodyOf.ContainsKey(kv.Key)) bodyOfKey[kv.Value] = mech.bodyOf[kv.Key];
    var fixedCount = 0;
    foreach (var t in touching) {
        int ra, rb;
        var ta = turnsWith.TryGetValue(t.Item1, out ra);
        var tb = turnsWith.TryGetValue(t.Item2, out rb);
        if (ta != tb || (ta && ra != rb)) continue;   // across a shaft that turns
        if (!bodyOfKey.ContainsKey(t.Item1) || !bodyOfKey.ContainsKey(t.Item2) || bodyOfKey[t.Item1] != bodyOfKey[t.Item2]) continue;   // across a pivot
        var before = mates.Count;
        Add("rigid", t.Item1, t.Item2, centers[t.Item1].center, UnityEngine.Vector3.up);
        if (mates.Count > before) fixedCount++;
    }
    // write OUT
    using (var src = new System.IO.Compression.ZipArchive(System.IO.File.OpenRead(path), System.IO.Compression.ZipArchiveMode.Read))
    using (var dst = new System.IO.Compression.ZipArchive(System.IO.File.Create(output), System.IO.Compression.ZipArchiveMode.Create)) {
        foreach (var entry in src.Entries) {
            var copy = dst.CreateEntry(entry.FullName);
            using (var from = entry.Open()) using (var to = copy.Open()) {
                if (entry.FullName == "assembly.json") {
                    var json = Newtonsoft.Json.Linq.JObject.Parse(new System.IO.StreamReader(from).ReadToEnd());
                    json["mates"] = mates; json["grounded"] = new Newtonsoft.Json.Linq.JArray(); json["groups"] = new Newtonsoft.Json.Linq.JArray();
                    var bytes = System.Text.Encoding.UTF8.GetBytes(json.ToString(Newtonsoft.Json.Formatting.None));
                    to.Write(bytes, 0, bytes.Length);
                }
                else from.CopyTo(to);
            }
        }
    }
    System.IO.File.WriteAllText("Temp/cad_out.txt", "frame check " + check.ToString("0.0000") + "\", mapped " + keyOf.Count + " of " + bodies.Count + ", mates " + mates.Count + " (" + fixedCount + " fixed from touching), rotors " + ri + ", pins " + mech.pins.Count + "\n" + sb);
    return "derived " + mates.Count;
}
return "?";
