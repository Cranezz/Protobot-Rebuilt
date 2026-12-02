// (Play, a game running) Temp/physwatch.txt "start" adds a watcher (Editor/PhysWatchHolder); "read" reports since start:
// the robot's top speed and most tilt, each game piece's top speed, lift and spin
var cmd = System.IO.File.ReadAllText("Temp/physwatch.txt").Trim();
var type = System.AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType("PhysWatchHolder")).FirstOrDefault(t => t != null);
if (type == null) return "no PhysWatchHolder type";
var go = GameObject.Find("Phys Watch");
if (cmd == "start") {
    if (go != null) UnityEngine.Object.Destroy(go);
    go = new GameObject("Phys Watch");
    go.AddComponent(type);
    return "watching";
}
if (go == null) return "no watcher";
var c = go.GetComponent(type);
return (string)type.GetMethod("Report").Invoke(c, null);
