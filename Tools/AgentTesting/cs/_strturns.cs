// (Play, a string on a pulley) #48: selects the string and clicks its Turns stepper (Temp/strturns.txt: "More" / "Less" / "read" / "tie"
// = the pulley end tied instead, what a new route there starts with). Says the turns and the messages on screen.
var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var c = System.IO.File.ReadAllText("Temp/strturns.txt").Trim(); Protobot.Motion.StringLine line = null; foreach (var l in Protobot.Motion.StringLine.All) if (l != null) line = l;
var o = "";
if (c == "first") return "a new one starts with " + Protobot.Motion.StringUi.FirstTurns(line.nodes) + ", fits " + Protobot.Motion.StringUi.GrooveTurns(line.nodes.Last(n => n.spool).post, line.kind.PathRadius).Count;
if (c == "read") Protobot.Motion.StringEditor.Select(line);
else foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) { if (b.name != c) continue; var p = b.transform; var hit = false; for (var k = 0; k < 3 && p != null; k++) { foreach (var t in p.GetComponentsInChildren<TMPro.TMP_Text>()) if (t.text == "Turns") hit = p.GetComponentsInChildren<UnityEngine.UI.Button>().Length <= 2; if (hit) break; p = p.parent; } if (hit) { b.onClick.Invoke(); o += "clicked "; break; } }
o += "turns " + line.turns; foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None)) if (t.isActiveAndEnabled && t.text.StartsWith("Only ")) o += " | says: " + t.text; return o + " | " + line.Describe().Split('\n')[0];
