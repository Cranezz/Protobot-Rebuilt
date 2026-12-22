// PlayerPrefs of the editor's player, kept and put back round a test. Temp/prefs.txt: "save" (all of them into
// Temp/prefs_keep.txt, never over an existing one) / "diff" / "restore" (values that changed go back, new keys go) /
// "del KEY KEY..." / "get KEY..." / "set KEY int|string VALUE" (a space in a value is fine).
var cmd = System.IO.File.ReadAllText("Temp/prefs.txt").Trim();
const string keep = "Temp/prefs_keep.txt";
var path = @"Software\Unity\UnityEditor\" + UnityEditor.PlayerSettings.companyName + @"\" + UnityEditor.PlayerSettings.productName;
System.Func<System.Collections.Generic.Dictionary<string, string>> read = () => {
    var all = new System.Collections.Generic.Dictionary<string, string>();
    var reg = typeof(object).Assembly.GetType("Microsoft.Win32.Registry");   // (two assemblies have the type)
    var user = reg.GetField("CurrentUser").GetValue(null);
    var key = user.GetType().GetMethod("OpenSubKey", new[] { typeof(string) }).Invoke(user, new object[] { path });
    if (key == null) return all;
    {
        foreach (var raw in (string[])key.GetType().GetMethod("GetValueNames").Invoke(key, null)) {
            var at = raw.LastIndexOf("_h");
            if (at < 0) continue;
            var name = raw.Substring(0, at);
            if (!PlayerPrefs.HasKey(name)) continue;
            // string, else int, else float (told apart by a default only one of them gives back)
            var s = PlayerPrefs.GetString(name, "\u0001");
            if (s != "\u0001") { all[name] = "s" + s; continue; }
            var i1 = PlayerPrefs.GetInt(name, -987654); var i2 = PlayerPrefs.GetInt(name, -987653);
            if (i1 == i2) all[name] = "i" + i1;
            else all[name] = "f" + PlayerPrefs.GetFloat(name).ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
    return all;
};
System.Func<string, string> enc = s => System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s));
System.Func<string, string> dec = s => System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(s));
if (cmd == "save") {
    if (System.IO.File.Exists(keep)) return "already kept";
    PlayerPrefs.Save();
    var now = read();
    System.IO.File.WriteAllLines(keep, now.Select(kv => enc(kv.Key) + " " + enc(kv.Value)));
    return "kept " + now.Count + " from " + path;
}
if (cmd.StartsWith("del ")) { foreach (var k in cmd.Substring(4).Split(' ')) PlayerPrefs.DeleteKey(k); PlayerPrefs.Save(); return "deleted"; }
if (cmd.StartsWith("get ")) return string.Join("\n", cmd.Substring(4).Split(' ').Select(k => k + " = " + (read().TryGetValue(k, out var v) ? v : "(none)")));
if (cmd.StartsWith("set ")) {
    var p = cmd.Split(new[] { ' ' }, 4);
    if (p[2] == "int") PlayerPrefs.SetInt(p[1], int.Parse(p[3])); else PlayerPrefs.SetString(p[1], p[3]);
    PlayerPrefs.Save(); return "set";
}
PlayerPrefs.Save();
var old = System.IO.File.ReadAllLines(keep).Select(l => l.Split(' ')).ToDictionary(a => dec(a[0]), a => dec(a[1]));
var cur = read();
var sb = new System.Text.StringBuilder();
System.Func<string, bool> skip = k => k.StartsWith("unity.") || k.Contains("services") || k.Contains("session");   // (sign-in tokens refresh by themselves)
foreach (var kv in old) {
    if (skip(kv.Key) || (cur.TryGetValue(kv.Key, out var v) && v == kv.Value)) continue;
    sb.AppendLine("changed " + kv.Key + ": " + kv.Value.Substring(0, Mathf.Min(60, kv.Value.Length)) + " -> " + (cur.ContainsKey(kv.Key) ? cur[kv.Key].Substring(0, Mathf.Min(60, cur[kv.Key].Length)) : "(gone)"));
    if (cmd != "restore") continue;
    var body = kv.Value.Substring(1);
    if (kv.Value[0] == 's') PlayerPrefs.SetString(kv.Key, body);
    else if (kv.Value[0] == 'i') PlayerPrefs.SetInt(kv.Key, int.Parse(body));
    else PlayerPrefs.SetFloat(kv.Key, float.Parse(body, System.Globalization.CultureInfo.InvariantCulture));
}
foreach (var k in cur.Keys.Where(k => !old.ContainsKey(k) && !skip(k))) {
    sb.AppendLine("new " + k + " = " + cur[k].Substring(0, Mathf.Min(60, cur[k].Length)));
    if (cmd == "restore") PlayerPrefs.DeleteKey(k);
}
PlayerPrefs.Save();
return sb.Length == 0 ? "same" : sb.ToString();
