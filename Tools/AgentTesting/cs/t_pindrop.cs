// (Play, a game running) drops the N nearest pins (Temp/pindrop.txt N) onto the robot from 3" over its top, spread over
// its footprint, at rest; then "check" in t_pinstuck says whether any sank in
var n = int.Parse(System.IO.File.ReadAllText("Temp/pindrop.txt").Trim());
var robot = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16).ToList();
var b = new Bounds(robot[0].worldCenterOfMass, Vector3.zero);
foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.gameObject.layer == 16)) b.Encapsulate(c.bounds);
var pins = UnityEngine.Object.FindObjectsByType<Protobot.Game.Pin>(FindObjectsSortMode.None).Select(p => p.GetComponentInParent<Rigidbody>()).Where(r => r != null).Distinct()
    .OrderBy(r => (r.position - b.center).sqrMagnitude).Take(n).ToList();
var rng = new System.Random(3);
var i = 0;
foreach (var r in pins) {
    var x = Mathf.Lerp(b.min.x + 2f, b.max.x - 2f, (float)rng.NextDouble());
    var z = Mathf.Lerp(b.min.z + 2f, b.max.z - 2f, (float)rng.NextDouble());
    r.position = new Vector3(x, b.max.y + 3f + i * 7f, z);
    r.rotation = Quaternion.Euler(rng.Next(0, 360), rng.Next(0, 360), 0f);
    r.linearVelocity = Vector3.zero; r.angularVelocity = Vector3.zero;
    r.WakeUp();
    i++;
}
return "dropped " + pins.Count + " over robot box " + b.min.ToString("F1") + " - " + b.max.ToString("F1");
