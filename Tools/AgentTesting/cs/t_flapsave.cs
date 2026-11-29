// "tool I": flaps on chain I through the tool's click (undo step); "save" / "load" / "list" / "undo" / "redo"
var a = System.IO.File.ReadAllText("Temp/flapsave.txt").Trim().Split(' ');
var path = System.IO.Path.GetFullPath("Temp/flap_roundtrip.pbb");
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
System.Func<string> List = () => {
    var o = new System.Text.StringBuilder();
    foreach (var t in Protobot.Motion.ZipTie.All.Where(t => t != null && t.gameObject.activeInHierarchy && t.gameObject.layer != 12 && t.tail > 0f)) o.Append("tie " + t.Describe().Replace("\n", " / ") + " head " + t.headLocal.ToString("F2") + "\n");
    foreach (var c in Protobot.Motion.ChainLoop.All.Where(c => c != null && c.gameObject.activeInHierarchy && c.gameObject.layer != 12 && c.flapSpacing > 0f).OrderBy(c => c.transform.position.x)) o.Append("chain " + c.GetComponent<Parts_List.PartName>().name + " " + c.Links.Count(l => l.Find("Flap") != null) + " shown\n");
    return o.ToString();
};
if (a[0] == "tool") {
    var list = Protobot.Motion.ChainLoop.All.Where(c => c != null && !Protobot.Extensions.IsDeleted(c.gameObject)).OrderBy(c => c.transform.position.x).ThenBy(c => c.transform.position.z).ToList();
    Protobot.Motion.ZipTieTool.Begin();
    var tool = UnityEngine.Object.FindFirstObjectByType<Protobot.Motion.ZipTieTool>();
    var s = (Protobot.Motion.ZipTieUi.Settings)typeof(Protobot.Motion.ZipTieTool).GetField("settings", flags).GetValue(null);
    s.flap = true; s.spacing = 2f; s.flapLength = 2f; s.size = null;
    typeof(Protobot.Motion.ZipTieTool).GetMethod("FlapChain", flags).Invoke(tool, new object[] { list[int.Parse(a[1])] });
    Protobot.Motion.ZipTieTool.Stop();
    return List();
}
if (a[0] == "save") { Protobot.Builds.BuildFile.Write(path, Protobot.Builds.SceneBuild.ToBuildData()); return "saved\n" + List(); }
if (a[0] == "load") { Protobot.PartsManager.DestroyLoadedObjects(); Protobot.Builds.SceneBuild.GenerateBuild(Protobot.Builds.BuildFile.Read(path)); return "loaded"; }
if (a[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); return "undone\n" + List(); }
if (a[0] == "redo") { Protobot.StateSystems.StateSystem.instance.Redo(); return "redone\n" + List(); }
return List();
