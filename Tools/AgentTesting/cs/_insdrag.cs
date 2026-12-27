// (Play, a gear selected, its Actions tab) #51: the color picker opened from "More colors", three colors given 2 frames apart as a
// drag does, then left to rest: how many undo steps that made. Then a color given and the picker closed at once.
var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var PT = typeof(Protobot.Interface.PartProperties); var panel = PT.GetField("instance", BF).GetValue(null); var part = (GameObject)PT.GetField("shownPart", BF).GetValue(panel); var body = (RectTransform)PT.GetField("body", BF).GetValue(panel);
System.Action<int> Fr = n => System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor").GetMethod("Frames").Invoke(null, new object[] { n });
var CP = typeof(Protobot.Interface.ColorPickerPanel); var o = "";
System.Func<string> St = () => "[" + part.GetComponent<Protobot.SavedObject>().state + "]";
System.Action Open = () => { foreach (var b in body.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == "More colors") { b.onClick.Invoke(); break; } };
var list = new System.Collections.Generic.List<GameObject> { part };
Open(); Fr(3); o += "open " + CP.GetProperty("IsOpen", BF).GetValue(null) + " was " + St() + "\n";
foreach (var h in new[] { "102030", "405060", "A0B0C0" }) { PT.GetMethod("PickColor", BF).Invoke(panel, new object[] { list, h }); Fr(2); }
o += "during " + St() + "\n"; var t = Time.unscaledTime; var k = 0; while (Time.unscaledTime < t + 0.9f && k++ < 60) { System.Threading.Thread.Sleep(20); Fr(1); }
o += "after " + St() + " still open " + CP.GetProperty("IsOpen", BF).GetValue(null) + "\n";
Protobot.StateSystems.StateSystem.instance.Undo(); Fr(2); o += "undo " + St() + "\n"; Protobot.StateSystems.StateSystem.instance.Redo(); Fr(2); o += "redo " + St() + "\n";
PT.GetMethod("PickColor", BF).Invoke(panel, new object[] { list, "334455" }); Fr(1); var close = CP.GetMethod("Close", BF); if (close != null && close.GetParameters().Length == 0) close.Invoke(null, null); Fr(3);
o += "closed " + St() + "\n"; Protobot.StateSystems.StateSystem.instance.Undo(); Fr(2); o += "undo " + St() + "\n"; return o;
