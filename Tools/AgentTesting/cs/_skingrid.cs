// Build 166 (Play): a grid of plates, one per skin (Temp/skingrid.txt: "new" = the Color case's and the new finishes,
// "all" = every non-retired skin, "clear"), for pictures of the skins; then cs/_r6.cs renders it.
var mode = System.IO.File.Exists("Temp/skingrid.txt") ? System.IO.File.ReadAllText("Temp/skingrid.txt").Trim() : "new";
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None))
    if (o.name.StartsWith("skingrid")) { o.name = "gone"; o.gameObject.SetActive(false); UnityEngine.Object.Destroy(o.gameObject); }
if (mode == "clear") return "cleared";



var id = "PLTE-5-10";
var skins = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(Protobot.Online.Cosmetics.All, i => Protobot.Online.Cosmetics.IsSkin(i) && !i.retired
    && (mode == "all" || i.id.Split('.').Length > 2 || i.id == "finish.fire" || i.id == "finish.mint" || i.id == "finish.wood" || i.id == "finish.diamond" || i.id == "finish.split")));
int n = 0, cols = 6;
foreach (var skin in skins) {
    var pos = new UnityEngine.Vector3(200 + (n % cols) * 4.5f, 0.2f, 200 - (n / cols) * 6.5f);
    var part = Protobot.PartsManager.GeneratePart(id, pos, UnityEngine.Quaternion.identity);
    part.name = "skingrid " + skin.id;
    var r = part.GetComponent<UnityEngine.MeshRenderer>(); var f = part.GetComponent<UnityEngine.MeshFilter>();
    var mats = r.sharedMaterials;
    for (int i = 0; i < mats.Length; i++) mats[i] = Protobot.Online.PartSkins.MaterialFor(skin, mats[i], f.sharedMesh, part.transform.lossyScale);
    r.sharedMaterials = mats; n++;
}
return id + ": " + n + " skins: " + string.Join(", ", System.Linq.Enumerable.Select(skins, s => s.name));
