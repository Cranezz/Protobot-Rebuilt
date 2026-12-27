// (Play) #50: t_platex's plates laid out flat (rows along z), so both faces show from above and below.
var n = 0;
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.name.StartsWith("PlateX")) {
    var i = int.Parse(p.name.Substring(6));
    p.transform.position = new Vector3((i % 5) * 3f, 3f, (i / 5) * 6f); n++;
}
return n;
