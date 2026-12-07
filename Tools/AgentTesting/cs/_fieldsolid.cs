// (Play) Temp/fieldsolid.txt: "place ID DZ" (a field part DZ inches ahead of the build's box, +Z), "info" (sim field colliders, robot middle).
var c = System.IO.File.ReadAllText("Temp/fieldsolid.txt").Trim().Split(' ');
var parts = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(q => q.gameObject.activeInHierarchy).ToList();
if (c[0] == "place") {
    var b = new Bounds(parts[0].transform.position, Vector3.zero);
    foreach (var r in parts.SelectMany(p => p.GetComponentsInChildren<Renderer>())) b.Encapsulate(r.bounds);
    var go = Protobot.PartsManager.GeneratePart(c[1], new Vector3(b.center.x, b.min.y, b.max.z + float.Parse(c[2])), Quaternion.identity);
    var gb = new Bounds(go.transform.position, Vector3.zero);
    foreach (var r in go.GetComponentsInChildren<Renderer>()) gb.Encapsulate(r.bounds);
    return "robot " + b.min + " " + b.max + "\npart " + gb.min + " " + gb.max;
}
var s = "";
var field = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(x => x.gameObject.layer == 19).ToList();
s += "field colliders " + field.Count + "\n";
var robot = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(x => x.gameObject.layer == 16).OrderByDescending(x => x.mass).FirstOrDefault();
if (robot != null) s += "robot body " + robot.worldCenterOfMass + " v " + robot.linearVelocity.magnitude;
return s;
