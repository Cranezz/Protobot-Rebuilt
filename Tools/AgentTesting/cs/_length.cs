// (Play) changes the first uncut generated C-channel's length: Temp/length.txt "DELTA low|high" or "undo"; reports its end holes before/after
var arg = System.IO.File.ReadAllText("Temp/length.txt").Trim().Split(' ');
if (arg[0] == "undo") { UnityEngine.Object.FindAnyObjectByType<Protobot.StateSystems.StateSystem>().Undo(); return "undone; parts with CCHL: " + System.Linq.Enumerable.Count(Protobot.PartsManager.FindLoadedObjects(), p => p != null && p.activeInHierarchy && p.GetComponent<Protobot.SavedObject>().id.StartsWith("CCHL")); }
GameObject part = null; string t, s; int n = 0;
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy && Protobot.Tools.PartLength.CanChange(p, out t, out s, out n) && p.GetComponent<Protobot.SavedObject>().id.StartsWith("CCHL")) { part = p; break; }
if (part == null) return "no channel";
Protobot.Tools.PartLength.CanChange(part, out t, out s, out n);
var first = part.transform.TransformPoint(new Vector3(0.5f * (-n + 1) / 2f, 0, 0)); var last = part.transform.TransformPoint(new Vector3(-0.5f * (-n + 1) / 2f, 0, 0));
var made = Protobot.Tools.PartLength.Change(part, n + int.Parse(arg[0]), arg[1] == "low");
if (made == null) return "nothing";
int m; Protobot.Tools.PartLength.CanChange(made, out t, out s, out m);
var first2 = made.transform.TransformPoint(new Vector3(0.5f * (-m + 1) / 2f, 0, 0)); var last2 = made.transform.TransformPoint(new Vector3(-0.5f * (-m + 1) / 2f, 0, 0));
return part.GetComponent<Protobot.SavedObject>().id + " -> " + made.GetComponent<Protobot.SavedObject>().id + " first hole moved " + (first2 - first).magnitude.ToString("F3") + " last moved " + (last2 - last).magnitude.ToString("F3") + " old active " + part.activeInHierarchy + " old deleted layer " + part.layer;
