// Game view size for pictures, without taking the focus. Temp/gvsize.txt: "W H" (a fixed size, added when it isn't there; the size it
// had is kept in Temp/gvwas.txt) / "back" (the size it had again, the added ones removed).
var a = System.IO.File.ReadAllText("Temp/gvsize.txt").Trim().Split(' ');
var asm = typeof(UnityEditor.EditorWindow).Assembly; var F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var ST = asm.GetType("UnityEditor.GameViewSizes"); var inst = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(ST).GetProperty("instance").GetValue(null);
var group = ST.GetMethod("GetGroup").Invoke(inst, new object[] { (int)UnityEditor.GameViewSizeGroupType.Standalone }); var G = group.GetType();
var view = UnityEditor.EditorWindow.GetWindow(asm.GetType("UnityEditor.GameView"), false, null, false); var sel = view.GetType().GetProperty("selectedSizeIndex", F);
System.Func<int> Count = () => (int)G.GetMethod("GetTotalCount").Invoke(group, null);
System.Func<int, string> Name = i => { var s = G.GetMethod("GetGameViewSize").Invoke(group, new object[] { i }); return (string)s.GetType().GetProperty("baseText").GetValue(s); };
var had = System.IO.File.Exists("Temp/gvwas.txt") ? System.IO.File.ReadAllText("Temp/gvwas.txt").Trim() : "";
if (a[0] == "back") {
    if (had != "") sel.SetValue(view, int.Parse(had));
    for (var i = Count() - 1; i >= 0; i--) if (Name(i).StartsWith("Agent ")) G.GetMethod("RemoveCustomSize").Invoke(group, new object[] { i });
    System.IO.File.WriteAllText("Temp/gvwas.txt", ""); return "back to " + sel.GetValue(view);
}
if (had == "") System.IO.File.WriteAllText("Temp/gvwas.txt", sel.GetValue(view).ToString());
var want = "Agent " + a[0] + "x" + a[1]; var at = -1; for (var i = 0; i < Count(); i++) if (Name(i) == want) at = i;
if (at < 0) {
    var T = asm.GetType("UnityEditor.GameViewSize"); var K = asm.GetType("UnityEditor.GameViewSizeType");
    G.GetMethod("AddCustomSize").Invoke(group, new object[] { T.GetConstructor(new[] { K, typeof(int), typeof(int), typeof(string) }).Invoke(new object[] { System.Enum.Parse(K, "FixedResolution"), int.Parse(a[0]), int.Parse(a[1]), want }) });
    at = Count() - 1;
}
sel.SetValue(view, at); return want + " at " + at + ", screen " + Screen.width + "x" + Screen.height;
