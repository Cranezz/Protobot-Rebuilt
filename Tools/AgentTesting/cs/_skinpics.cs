// Build 155: shows skins on the open build's metal for pictures, without using any (the materials are put on directly;
// reopen the build to undo). Temp/skinpics.txt: "ID [ID2]" (ID on the C-channels, ID2 on everything else metal).
var w = System.IO.File.ReadAllText("Temp/skinpics.txt").Trim().Split(' ');
var a = Protobot.Online.Cosmetics.Find(w[0]); var b = w.Length > 1 ? Protobot.Online.Cosmetics.Find(w[1]) : a;
int n = 0;
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) {
    if (p == null) continue; var so = p.GetComponent<Protobot.SavedObject>(); if (so == null || so.id == null) continue;
    var id = so.id; bool chan = id.StartsWith("CCHL") || id.StartsWith("CHNL") || id.StartsWith("UCHL");
    bool metal = chan || id.StartsWith("ANGL") || id.StartsWith("PLTE") || id.StartsWith("RAIL");
    if (!metal) continue;
    var r = p.GetComponent<UnityEngine.MeshRenderer>(); var f = p.GetComponent<UnityEngine.MeshFilter>(); if (r == null || f == null) continue;
    var mats = r.sharedMaterials;
    for (int i = 0; i < mats.Length; i++) mats[i] = Protobot.Online.PartSkins.MaterialFor(chan ? a : b, mats[i], f.sharedMesh, p.transform.lossyScale);
    r.sharedMaterials = mats; n++;
}
return "skinned " + n;
