// Skins round trip: "save" writes the open build to Temp/skins.pbb, "load" opens it again, "undo" one undo step,
// "read" lists every part with skins and its renderer's material names.
var cmd = System.IO.File.ReadAllText("Temp/skinsave.txt").Trim();
var path = System.IO.Path.GetFullPath("Temp/skins.pbb");
if (cmd == "save") { Protobot.Builds.BuildFile.Write(path, Protobot.Builds.SceneBuild.ToBuildData()); return "saved"; }
if (cmd == "load") { Protobot.PartsManager.DestroyLoadedObjects(); Protobot.Builds.SceneBuild.GenerateBuild(Protobot.Builds.BuildFile.Read(path)); return "loaded"; }
if (cmd == "undo") { UnityEngine.Object.FindAnyObjectByType<Protobot.StateSystems.StateSystem>().Undo(); return "undone"; }
var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
    var t = Protobot.Motion.Dynamics.Token(s.gameObject, "skins");
    if (string.IsNullOrEmpty(t)) continue;
    var r = s.GetComponent<Renderer>();
    sb.Append(s.id + " [" + t + "] mats: " + string.Join(",", System.Linq.Enumerable.Select(r.sharedMaterials, m => m == null ? "null" : m.name)) + "\n");
}
return sb.Length == 0 ? "no skins" : sb.ToString();
