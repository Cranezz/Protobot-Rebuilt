var sb = new System.Text.StringBuilder();
var f = System.IO.File.Exists("Temp/held.txt") ? System.IO.File.ReadAllText("Temp/held.txt").Trim() : "CCHL-1x2-25";
System.Func<UnityEngine.GameObject, string> N = g => (g.GetComponent<Protobot.SavedObject>() != null ? g.GetComponent<Protobot.SavedObject>().id : g.name) + "#" + (g.GetInstanceID() % 10000) + g.transform.position.ToString("F1");
foreach (var pr in Protobot.CadImport.CadHold.HeldPairs()) {
    var a = pr.a; var b = pr.b;
    if (a == null || b == null) continue;
    if (!N(a).Contains(f) && !N(b).Contains(f)) continue;
    sb.Append(N(a) + " = " + N(b) + "\n");
}
return sb.ToString();
