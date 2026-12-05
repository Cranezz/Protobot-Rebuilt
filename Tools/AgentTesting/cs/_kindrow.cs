// (Play) chooses a part in the parts list by its family/kind/name path (Temp/kindrow.txt "Spacers|Nylon (3/8\" OD)|1/4\"
// nylon spacer"), then lists the Sizes panel's Kind row choices; a 4th field "KIND" switches to that kind (as the row does).
var arg = System.IO.File.ReadAllText("Temp/kindrow.txt").Trim().Split('|');
var browser = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.PartsBrowser>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public;
System.Func<System.Collections.Generic.IEnumerable<Protobot.Interface.CatalogNode>, string, Protobot.Interface.CatalogNode> find = (list, n) => { foreach (var x in list) if (x.name == n) return x; return null; };
var fam = find(Protobot.Interface.PartsCatalog.Nodes, arg[0]);
var kind = find(fam.children, arg[1]);
var leaf = find(kind.children, arg[2]);
if (leaf == null) { var names = ""; foreach (var c in kind.children) names += c.name + "; "; return "no leaf: " + names; }
typeof(Protobot.Interface.PartsBrowser).GetMethod("Choose", flags).Invoke(browser, new object[] { leaf });
var r = "chose " + leaf.name + " (" + leaf.typeId + " " + leaf.p1 + " " + leaf.p2 + ")";
if (arg.Length > 3) {
    var target = find(fam.children, arg[3]);
    if (target == null) { var ks = ""; foreach (var c in fam.children) ks += c.name + "; "; return "no kind: " + ks; }
    var nearest = (Protobot.Interface.CatalogNode)typeof(Protobot.Interface.PartsBrowser).GetMethod("NearestSize", flags).Invoke(null, new object[] { target, Protobot.Interface.PartsBrowser.SizeOf(leaf) });
    typeof(Protobot.Interface.PartsBrowser).GetMethod("Choose", flags).Invoke(browser, new object[] { nearest });
    r += " -> " + nearest.name + " (" + nearest.typeId + " " + nearest.p1 + " " + nearest.p2 + ")";
}
var footer = (UnityEngine.RectTransform)typeof(Protobot.Interface.PartsBrowser).GetField("footer", flags).GetValue(browser);
var row = footer.Find("Kind");
r += row != null ? "; Kind row: " + string.Join(" / ", System.Linq.Enumerable.Select(row.GetComponentsInChildren<TMPro.TMP_Text>(true), t => t.text)) : "; no Kind row";
return r;
