// (Play, a build open) #49, #51: the part panel's Insert rows. Temp/insui.txt: "pick K" (the main part and K-1 more that take an
// insert) / "open" (the Insert list) / "choose N" (its Nth line, clicked) / "swatch NAME" (clicked) / "picker HEX" (the color
// picker opened on More colors, HEX given to it) / "state" (rows, what the list says, undo count)
var c = System.IO.File.ReadAllText("Temp/insui.txt").Trim().Split(' '); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var PT = typeof(Protobot.Interface.PartProperties); var panel = (Protobot.Interface.PartProperties)PT.GetField("instance", BF).GetValue(null); var body = (RectTransform)PT.GetField("body", BF).GetValue(panel);
var o = "";
System.Func<string, Transform> Find = n => { foreach (var t in body.GetComponentsInChildren<Transform>()) if (t.name == n) return t; return null; };
if (c[0] == "pick") {
    var main = (GameObject)PT.GetField("shownPart", BF).GetValue(panel); var k = 0;
    var MS = typeof(Protobot.Tools.MultiSelect); var list = (System.Collections.Generic.List<GameObject>)MS.GetField("extra", BF).GetValue(null); list.Clear();
    foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p != main && !Protobot.Extensions.IsDeleted(p) && Protobot.Motion.Inserts.Offered(p) && ++k < int.Parse(c[1])) list.Add(p);
    MS.GetField("primary", BF).SetValue(null, Protobot.Tools.SelectTool.SelectedPart); MS.GetMethod("Show", BF).Invoke(null, null);
}
if (c[0] == "open") Find("Insert").GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
if (c[0] == "choose") { var P = typeof(Protobot.Interface.Popup); var open = P.GetField("open", BF).GetValue(null); var go = open as GameObject ?? ((Component)open).gameObject; var i = 0; foreach (var b in go.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.GetComponentInChildren<TMPro.TMP_Text>() != null && i++ == int.Parse(c[1])) { o += "clicked " + b.GetComponentInChildren<TMPro.TMP_Text>().text + "\n"; b.onClick.Invoke(); break; } }
if (c[0] == "swatch") { var row = Find("Insert color"); foreach (var b in row.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == string.Join(" ", c.Skip(1).ToArray())) { b.onClick.Invoke(); o += "clicked\n"; } }
if (c[0] == "picker") PT.GetMethod("PickColor", BF).Invoke(panel, new object[] { new System.Collections.Generic.List<GameObject> { (GameObject)PT.GetField("shownPart", BF).GetValue(panel) }, c[1] });
var set = Find("Settings"); o += set == null ? "no rows" : "rows: " + string.Join(" | ", set.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text).ToArray()) + " swatches " + (Find("Insert color") == null ? 0 : Find("Insert color").GetComponentsInChildren<UnityEngine.UI.Button>().Length) + " ring " + (Find("Ring") != null);
var h = body.parent as RectTransform; o += "\npanel texts: " + string.Join(" | ", panel.GetComponentsInChildren<TMPro.TMP_Text>().Where(t => t.isActiveAndEnabled).Select(t => t.text).Take(9).ToArray());
return o;
