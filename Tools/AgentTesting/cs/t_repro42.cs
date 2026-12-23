// Issue #42 repro helper. Usage: Temp/r42.txt holds "choice N", "fake on", "fake off" or "read".
// "fake on" adds a BuildTogether component (what a real session has) and sets BuildTogether.Current to it.
var root = System.IO.Path.GetFullPath("Temp/r42.txt");
var cmd = System.IO.File.Exists(root) ? System.IO.File.ReadAllText(root).Trim() : "read";
var bf = typeof(Protobot.Game.BuildField);
var btType = typeof(Protobot.Online.BuildTogether);
var backing = btType.GetField("<Current>k__BackingField", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
if (cmd.StartsWith("choice ")) bf.GetProperty("Choice").SetValue(null, int.Parse(cmd.Substring(7)));
if (cmd == "fake on") {
    var go = UnityEngine.GameObject.Find("R42 Build together") ?? new UnityEngine.GameObject("R42 Build together");
    var bt = go.GetComponent(btType) ?? go.AddComponent(btType);
    backing.SetValue(null, bt);
}
if (cmd == "fake off") {
    var go = UnityEngine.GameObject.Find("R42 Build together");
    if (go != null) UnityEngine.Object.DestroyImmediate(go);
    backing.SetValue(null, null);
}
return "cmd=" + cmd + " backingNull=" + (backing == null) + " choice=" + bf.GetProperty("Choice").GetValue(null) + " Active=" + btType.GetProperty("Active").GetValue(null) + " Shown=" + bf.GetProperty("Shown").GetValue(null);
