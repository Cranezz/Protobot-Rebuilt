// Build 191 (Play): pictures of the new hats, charms and skins. Temp/newitems.txt: "hats" / "charms" / "skins" / "plates"
// / "clear". Builds them at (5000, 0, 5000) in a row and renders the main camera to Temp/newitems_<what>.png.
var what = System.IO.File.ReadAllText("Temp/newitems.txt").Trim();
var old = UnityEngine.GameObject.Find("NewItemsRig"); if (old != null) UnityEngine.Object.DestroyImmediate(old);
if (what == "clear") return "cleared";
var root = new UnityEngine.GameObject("NewItemsRig");
var origin = new UnityEngine.Vector3(5000, 0, 5000);
string[] ids;
float step;
if (what == "hats") { ids = new[] { "hat.chef", "hat.santa", "hat.cowboy", "hat.viking", "hat.ufo" }; step = 7f; }
else if (what == "charms") { ids = new[] { "charm.mushroom", "charm.wrench", "charm.ghost", "charm.planet", "charm.crystal" }; step = 1.2f; }
else if (what == "plates") { ids = new[] { "plate.junkyard", "plate.plaid", "plate.ice", "plate.grid", "plate.inferno" }; step = 5f; }
else { ids = new[] { "finish.plaid", "finish.lowpoly", "finish.chevron", "finish.pinkcamo", "finish.rust", "finish.leopard", "finish.scales", "finish.redcarbon", "finish.ripple", "finish.ice", "finish.neongrid", "finish.inferno", "color.flake.gold", "color.candy.orange", "color.chameleon.ocean", "color.glitter.gold" }; step = 5f; }
int i = 0; var missing = "";
foreach (var id in ids) {
    var item = Protobot.Online.Cosmetics.Find(id);
    if (item == null) { missing += id + " "; continue; }
    UnityEngine.GameObject go;
    int col = what == "skins" ? i % 6 : i, row = what == "skins" ? i / 6 : 0;
    var at = origin + new UnityEngine.Vector3(col * step, 0, -row * step);
    if (what == "hats") go = Protobot.Online.Cosmetics.MakeHat(item);
    else if (what == "charms") go = Protobot.Online.PartCharms.Model(item);
    else {
        go = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
        go.transform.localScale = new UnityEngine.Vector3(4f, 0.2f, what == "plates" ? 2f : 4f);
        var r = go.GetComponent<UnityEngine.MeshRenderer>();
        r.sharedMaterial = Protobot.Online.Cosmetics.FinishFor(item);
        Protobot.Online.Cosmetics.FitFinish(r, go.GetComponent<UnityEngine.MeshFilter>().sharedMesh, go.transform.lossyScale);
    }
    go.transform.SetParent(root.transform, false);
    go.transform.position = at;
    i++;
}
var b = new UnityEngine.Bounds(); bool any = false;
foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
var cam = UnityEngine.Camera.main;
var p0 = cam.transform.position; var r0 = cam.transform.rotation; var o0 = cam.orthographic; var f0 = cam.fieldOfView; var m0 = cam.cullingMask;
cam.orthographic = false; cam.fieldOfView = 30f; cam.cullingMask = ~0;
var dir = UnityEngine.Quaternion.Euler(what == "skins" || what == "plates" ? 55f : 20f, what == "charms" ? 180f : 0f, 0f) * UnityEngine.Vector3.forward;
float dist = b.extents.magnitude / UnityEngine.Mathf.Tan(15f * UnityEngine.Mathf.Deg2Rad) * 0.9f;
cam.transform.position = b.center - dir * dist; cam.transform.rotation = UnityEngine.Quaternion.LookRotation(dir);
int W = 1600, H = 900;
var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt; cam.Render();
UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
cam.targetTexture = null; UnityEngine.RenderTexture.active = null; rt.Release();
System.IO.File.WriteAllBytes("Temp/newitems_" + what + ".png", tex.EncodeToPNG());
cam.transform.position = p0; cam.transform.rotation = r0; cam.orthographic = o0; cam.fieldOfView = f0; cam.cullingMask = m0;
return "made " + i + (missing.Length > 0 ? " missing " + missing : "");
