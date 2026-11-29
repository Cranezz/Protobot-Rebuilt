// (Play) Temp/drift.txt: "start" remembers the main body's place, "read" says how far it went since, its speed, and the
// fastest robot bodies' speeds. "noelements" switches off the build's game elements (test copies only).
var cmd = System.IO.File.ReadAllText("Temp/drift.txt").Trim();
if (cmd == "noelements") {
    var n = 0;
    foreach (var p in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None))
        if (p.gameObject.activeInHierarchy && p.id != null && Protobot.Game.SkillsGame.IsGameElement(p.id)) { p.gameObject.SetActive(false); n++; }
    return "switched off " + n;
}
var sb = Protobot.Motion.Sandbox.Instance;
if (sb == null) return "not simulating";
var f = typeof(Protobot.Motion.Sandbox).GetField("bodies", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var list = ((System.Collections.IEnumerable)f.GetValue(sb)).Cast<object>().ToList();
var rbF = list[0].GetType().GetField("rb");
var nodesF = list[0].GetType().GetField("nodes");
var nameOf = new System.Collections.Generic.Dictionary<Rigidbody, string>();
foreach (var b in list) { var r = (Rigidbody)rbF.GetValue(b); if (r != null) nameOf[r] = ((System.Collections.Generic.List<GameObject>)nodesF.GetValue(b)).Count + ": " + string.Join(", ", ((System.Collections.Generic.List<GameObject>)nodesF.GetValue(b)).Where(x => x != null).Select(x => x.name + "#" + Protobot.Builds.Timeline.IdOf(x.GetComponent<Protobot.SavedObject>())).Take(4)); }
var rbs = list.Select(b => (Rigidbody)rbF.GetValue(b)).Where(r => r != null).ToList();
var heavy = rbs.OrderByDescending(r => r.mass).First();
if (cmd == "start") { PlayerPrefs.SetString("t_drift", heavy.position.x + "," + heavy.position.y + "," + heavy.position.z + "," + Time.time + "," + heavy.rotation.eulerAngles.y); return "at " + heavy.position.ToString("F2"); }
var s = PlayerPrefs.GetString("t_drift").Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
var moved = heavy.position - new Vector3(s[0], s[1], s[2]);
var o = "after " + (Time.time - s[3]).ToString("0.0") + "s the main body moved " + moved.ToString("F2") + " (" + moved.magnitude.ToString("0.00") + "\"), turned " + Mathf.DeltaAngle(s.Length > 4 ? s[4] : 0f, heavy.rotation.eulerAngles.y).ToString("0.0") + " deg, v " + heavy.linearVelocity.ToString("F1") + " w " + (heavy.angularVelocity * Mathf.Rad2Deg).ToString("F0") + "\n";
foreach (var r in rbs.Where(r => r.mass > 0.02f).OrderByDescending(r => (r.linearVelocity - heavy.linearVelocity).magnitude).Take(6))
    o += "  " + r.name + " m " + r.mass.ToString("0.00") + " v " + r.linearVelocity.magnitude.ToString("0.0") + " w " + (r.angularVelocity.magnitude * Mathf.Rad2Deg).ToString("0") + " | " + nameOf[r] + "\n";
return o;
