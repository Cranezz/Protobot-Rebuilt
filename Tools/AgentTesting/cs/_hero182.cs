// (Play) Build 182's release picture: new skins on the open robot's biggest parts, the new charms, and a pretend stat
// tracker (in memory only) on the gold star. Clear afterwards by reopening the build.
var parts = new System.Collections.Generic.List<Protobot.SavedObject>();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) if (s.gameObject.activeInHierarchy && s.GetComponent<UnityEngine.Renderer>() != null) parts.Add(s);
parts.Sort((a, b) => b.GetComponent<UnityEngine.Renderer>().bounds.size.sqrMagnitude.CompareTo(a.GetComponent<UnityEngine.Renderer>().bounds.size.sqrMagnitude));
var C = Protobot.Online.Cosmetics.Counts;
var skins = new[] { "finish.aurora", "finish.circuit", "finish.electric", "finish.damascus", "finish.tiedye", "finish.snake", "finish.topo", "color.chameleon.fire" };
foreach (var id in skins) C[id] = 20;
var log = ""; int k = 0;
foreach (var p in parts) {
    if (k >= skins.Length) break;
    var id = p.id ?? "";
    if (!(id.StartsWith("CCHL") || id.StartsWith("CHNL") || id.StartsWith("PLTE") || id.StartsWith("ANGL"))) continue;
    var n = p.GetComponent<UnityEngine.Renderer>().sharedMaterials.Length;
    var slots = new System.Collections.Generic.List<int>(); for (int i = 0; i < n; i++) slots.Add(i);
    var ok = Protobot.Online.PartSkins.Apply(p.gameObject, slots, Protobot.Online.Cosmetics.Find(skins[k]));
    log += id + "=" + skins[k] + ":" + ok + " "; k++;
}
var t = Protobot.Online.Cosmetics.FindTracker("tfake");
if (t == null) { t = new Protobot.Online.Cosmetics.Tracker { id = "tfake", charm = "charm.star", stat = "points", n = 1482 }; Protobot.Online.Cosmetics.Trackers.Add(t); }
C["charm.star"] = 1; C["charm.rocket"] = 1; C["charm.donut"] = 1;
var charms = new[] { "charm.star", "charm.rocket", "charm.donut" };
int c = 0;
// the charms go on the channels nearest the camera (Temp/hero_dir.txt "x y z", the picture's side), so they show
var dir = new UnityEngine.Vector3(-1f, 0.45f, 1.2f);
if (System.IO.File.Exists("Temp/hero_dir.txt")) { var d = System.IO.File.ReadAllText("Temp/hero_dir.txt").Trim().Split(' '); dir = new UnityEngine.Vector3(float.Parse(d[0]), float.Parse(d[1]), float.Parse(d[2])); }
var near = new System.Collections.Generic.List<Protobot.SavedObject>(parts);
near.Sort((a, b) => UnityEngine.Vector3.Dot(b.GetComponent<UnityEngine.Renderer>().bounds.center, dir).CompareTo(UnityEngine.Vector3.Dot(a.GetComponent<UnityEngine.Renderer>().bounds.center, dir)));
foreach (var p in near) {
    if (c >= charms.Length) break;
    if (!(p.id ?? "").StartsWith("CCHL")) continue;
    var b = p.GetComponent<UnityEngine.Renderer>().bounds;
    if (c == 0 && !(p.id ?? "").StartsWith("CCHL-1x2-25")) continue;   // the star on an arm
    var at = b.center + dir.normalized * 0.7f + UnityEngine.Vector3.up * (c == 0 ? 2.5f : 0f);   // just in front of the part's face
    Protobot.Online.PartCharms.Hang(p.gameObject, Protobot.Online.Cosmetics.Find(charms[c]), p.transform.InverseTransformPoint(at), c == 0 ? "tfake" : null);
    log += "charm " + charms[c] + " on " + p.id + " "; c++;
}
return log;
