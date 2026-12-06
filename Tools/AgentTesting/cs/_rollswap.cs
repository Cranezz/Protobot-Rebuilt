// The demo robot's flex-wheel roller swapped for two 24T sprockets (at the outer wheels) for a band roller: Temp/rollrig.txt
var wheels = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None).Where(q => q.id != null && q.id.StartsWith("FWHL")).Select(q => q.gameObject).ToList();
var axis = UnityEngine.Vector3.right;
var xs = new System.Collections.Generic.List<UnityEngine.Vector3>();
foreach (var w in wheels) { xs.Add(w.GetComponent<UnityEngine.Renderer>().bounds.center); UnityEngine.Object.Destroy(w); }
xs = xs.OrderBy(v => v.x).ToList();
var ends = new[] { xs.First(), xs.Last() };
var s = new System.Text.StringBuilder();
foreach (var at in ends) {
  var part = Protobot.EditorTools.MotionTestRig.Make(System.IO.File.Exists("Temp/rollid.txt") ? System.IO.File.ReadAllText("Temp/rollid.txt").Trim() : "SPKT-Normal-24T", at, UnityEngine.Quaternion.LookRotation(axis));
  var f = Protobot.Motion.ChainLoop.SprocketFrame(part);
  part.transform.rotation = UnityEngine.Quaternion.FromToRotation(f.axis, axis) * part.transform.rotation;
  var f2 = Protobot.Motion.ChainLoop.SprocketFrame(part);
  part.transform.position += at - f2.center;
  s.Append(at.x + " " + at.y + " " + at.z + " ");
}
System.IO.File.WriteAllText("Temp/rollrig.txt", s.ToString().Trim());
return "removed " + wheels.Count + " wheels, sprockets at " + s;
