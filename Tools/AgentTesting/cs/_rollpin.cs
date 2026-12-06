var shaft = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None).Where(q => q.id != null && q.id.StartsWith("SHFT-Normal-12")).Select(q => q.gameObject).OrderBy(g => -g.GetComponent<UnityEngine.Renderer>().bounds.center.z).First();
var c = Protobot.Motion.Sandbox.SimPoint(shaft, shaft.GetComponent<UnityEngine.Renderer>().bounds.center);
var s = "roller " + c.ToString("F2");
foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None).Where(t => t.name == "Flap pin")) {
  var r = g.GetComponentsInChildren<UnityEngine.Renderer>(); var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds);
  var p = Protobot.Motion.Sandbox.SimPoint(g.gameObject, b.center);
  s += " | pin dz " + (p.z - c.z).ToString("F2") + " dy " + (p.y - c.y).ToString("F2") + " y " + p.y.ToString("F2");
}
return s;
