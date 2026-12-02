// (Play) parts panel: Temp/ptab.txt = "N" (0 parts, 1 inspect, 2 history) opens it on that tab; "click K" clicks the K-th history moment
var cmd = System.IO.File.ReadAllText("Temp/ptab.txt").Trim();
var pb = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.PartsBrowser>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
if (cmd.StartsWith("click")) {
    var k = int.Parse(cmd.Substring(6));
    var rows = pb.GetComponentsInChildren<UnityEngine.UI.Button>().Where(b => b.name == "Moment").ToList();
    if (k >= rows.Count) return "only " + rows.Count;
    rows[k].onClick.Invoke();
    return "clicked " + k + " of " + rows.Count + "; history open " + Protobot.Interface.HistoryView.IsOpen;
}
pb.GetType().GetMethod("SetCollapsed", flags).Invoke(pb, new object[] { false });
pb.GetType().GetMethod("SetTab", flags).Invoke(pb, new object[] { int.Parse(cmd) });
return "tab " + cmd;
