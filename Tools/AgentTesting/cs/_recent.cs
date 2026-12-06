// Clicks the home menu's recent build whose name contains Temp/recent.txt.
var want = System.IO.File.ReadAllText("Temp/recent.txt").Trim();
var launch = GameObject.Find("Launch Canvas");
foreach (var b in launch.GetComponentsInChildren<UnityEngine.UI.Button>())
    if (b.name.StartsWith("IconTextButtonBUILD") && b.GetComponentInChildren<TMPro.TMP_Text>().text.Contains(want)) { b.onClick.Invoke(); return "clicked " + want; }
return "none";
