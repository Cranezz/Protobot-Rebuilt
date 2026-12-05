// Selects a part of the open build (Temp/selpart.txt: an id prefix, e.g. MOTR or VXMOTIONPARTS-V5 Claw) in the
// Transform tool and frames it; "none" clears the selection.
var want = System.IO.File.ReadAllText("Temp/selpart.txt").Trim();
var mgr = GameObject.Find("Primary Selection Manager").GetComponent<Protobot.SelectionSystem.SelectionManager>();
Protobot.Interface.ToolRail.Select("Transform");
if (want == "none") { mgr.ClearCurrent(); return "cleared"; }
GameObject part = null;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None))
    if (s.gameObject.activeInHierarchy && s.id != null && s.id.StartsWith(want)) { part = s.gameObject; break; }
if (part == null) return "no part " + want;
mgr.SetCurrent(new Protobot.SelectionSystem.ObjectSelection { gameObject = part });
Protobot.PivotCamera.Main.MoveFocusPosition(part.GetComponent<Renderer>().bounds.center);
UnityEditor.EditorApplication.isPaused = false;
return "selected " + part.GetComponent<Protobot.SavedObject>().id;
