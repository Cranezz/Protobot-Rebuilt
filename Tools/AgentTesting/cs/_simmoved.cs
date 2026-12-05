// While simulating: the parts that moved most from where they were built (id, build position, move, rise).
var rows = new System.Collections.Generic.List<System.Tuple<float, string>>();
foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (o.id == null || !o.gameObject.activeInHierarchy) continue;
    var at = Protobot.Motion.Sandbox.SimPoint(o.gameObject, o.transform.position);
    var d = at - o.transform.position;
    rows.Add(System.Tuple.Create(d.magnitude, o.id + o.transform.position.ToString("F1") + " moved " + d.magnitude.ToString("F2") + " up " + d.y.ToString("F2")));
}
return string.Join("\n", rows.OrderByDescending(r => r.Item1).Take(14).Select(r => r.Item2));
