// (Play) the camera on the build's middle: Temp/aimrobot.txt "PITCH YAW DIST [dx dy dz]"
var f = System.IO.File.ReadAllText("Temp/aimrobot.txt").Trim().Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
Bounds? b = null;
foreach (var r in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.gameObject.activeInHierarchy).SelectMany(s => s.GetComponentsInChildren<Renderer>())) {
    if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; }
}
var c = b.Value.center + (f.Length > 5 ? new Vector3(f[3], f[4], f[5]) : Vector3.zero);
Protobot.PivotCamera.Main.SetTransform(c, new Vector3(f[0], f[1], 0f), -f[2]);
return "aimed at " + c;
