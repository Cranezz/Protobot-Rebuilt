// Sets the properties panel's tab (Temp/proptab.txt: 0 Style, 1 Actions) and refreshes it.
var n = int.Parse(System.IO.File.ReadAllText("Temp/proptab.txt").Trim());
UnityEngine.PlayerPrefs.SetInt("V2.Props.Tab", n);
var t = typeof(Protobot.Interface.PartProperties);
t.GetField("tab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, n);
var inst = t.GetField("instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
t.GetField("shownVersion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(inst, -1L);
return "tab " + n;
