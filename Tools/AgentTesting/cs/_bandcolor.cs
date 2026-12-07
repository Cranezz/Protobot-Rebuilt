// (Play) Temp/bandcolor.txt: COLOR -> sets the first band's color, saves; "read" -> each band's color, token tail, material color
var cmd = System.IO.File.ReadAllText("Temp/bandcolor.txt").Trim();
var all = Protobot.Motion.ElasticBand.All;
if (all.Count == 0) return "no bands";
if (cmd != "read") {
    var b = all[0];
    b.UseColor(cmd);
    b.Set(System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(b.posts, p => p.Copy())), b.bands, b.wraps, b.rest, b.Shape != null ? b.Shape.normal : Vector3.up);
}
var sb = new System.Text.StringBuilder();
foreach (var b in all) {
    var tok = Protobot.Motion.Dynamics.Token(b.gameObject, "loop");
    sb.Append("color '" + b.colorName + "' mat " + b.GetComponent<MeshRenderer>().sharedMaterial.color + " token ..." + tok.Substring(Mathf.Max(0, tok.Length - 20)) + "\n");
}
return sb.ToString();
