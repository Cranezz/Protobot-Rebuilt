// Build 166 (Edit mode): opens Tools > Protobot > Players and loads one player's inventory (Temp/invtest.txt: player id),
// then (second call, "read") returns what the window shows.
var t = System.Type.GetType("Protobot.EditorTools.PlayersBoard, Assembly-CSharp-Editor");
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
var arg = System.IO.File.ReadAllText("Temp/invtest.txt").Trim();
var win = UnityEditor.EditorWindow.GetWindow(t, false, "Players", false);
if (arg == "read") {
    var inv = t.GetField("inventory", flags).GetValue(win) as Newtonsoft.Json.Linq.JObject;
    var st = t.GetField("inventoryStatus", flags).GetValue(win);
    if (inv == null) return "status " + st;
    var owned = inv["owned"] as Newtonsoft.Json.Linq.JArray; var counts = inv["counts"] as Newtonsoft.Json.Linq.JObject;
    return "gears " + inv["gears"] + ", owned " + (owned?.Count ?? 0) + ", counted " + (counts?.Count ?? 0) + ", opened " + inv["opened"] + ": " + string.Join(",", System.Linq.Enumerable.Take(System.Linq.Enumerable.Select(owned ?? new Newtonsoft.Json.Linq.JArray(), x => x.ToString()), 12));
}
var rowT = t.GetNestedType("Row", flags);
var row = System.Activator.CreateInstance(rowT);
rowT.GetField("id").SetValue(row, arg); rowT.GetField("name").SetValue(row, "test");
t.GetMethod("LoadInventory", flags).Invoke(win, new[] { row });
return "loading";
