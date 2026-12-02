// (Play, Notebook open) Pictures, then the Parts pill N (Temp/nbpill.txt: 0 whole, 1 drivetrain, 2 pick)
var t = typeof(Protobot.Interface.NotebookPage);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
if (page == null) return "no notebook";
var sectionType = t.GetNestedType("Section", bf);
t.GetMethod("Show", bf, null, new[] { sectionType }, null).Invoke(page, new object[] { System.Enum.Parse(sectionType, "Pictures") });
var n = int.Parse(System.IO.File.ReadAllText("Temp/nbpill.txt").Trim());
var label = n == 0 ? "Whole robot" : n == 1 ? "Drivetrain" : "Pick parts";
var pill = page.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b => b.GetComponentInChildren<TMPro.TextMeshProUGUI>()?.text == label);
if (pill == null) return "no pill " + label;
pill.onClick.Invoke();
var chosen = (System.Collections.Generic.HashSet<GameObject>)t.GetField("chosen", bf).GetValue(page);
return "clicked " + label + ": chosen " + chosen.Count + " of " + Protobot.Interface.RobotPicture.Parts().Count();
