// (Play) Build 184: opens the plastic editor and its Guide (Temp/guide.txt "open" / "close")
var cmd = System.IO.File.ReadAllText("Temp/guide.txt").Trim();
if (cmd == "close") { foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(FindObjectsSortMode.None)) d.Close(); if (Protobot.Polycarb.SheetEditor.Instance != null) UnityEngine.Object.Destroy(Protobot.Polycarb.SheetEditor.Instance.gameObject); return "closed"; }
Protobot.Online.OnlineLaunch.CloseLaunchWindow();
if (Protobot.Polycarb.SheetEditor.Instance == null) Protobot.Polycarb.SheetEditor.Open();
var guide = Protobot.Polycarb.SheetEditor.Instance.transform.GetComponentsInChildren<UnityEngine.UI.Button>(true).FirstOrDefault(b => b.name == "Guide");
if (guide == null) return "no Guide button";
guide.onClick.Invoke();
return "guide opened";
