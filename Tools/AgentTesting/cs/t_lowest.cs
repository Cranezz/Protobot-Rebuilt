// the build's lowest renderers (world y of bounds min) with their part ids
var list = new System.Collections.Generic.List<System.ValueTuple<float, string>>();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) {
    if (Protobot.Extensions.IsDeleted(s.gameObject)) continue;
    var min = float.PositiveInfinity;
    foreach (var r in s.GetComponentsInChildren<MeshRenderer>()) min = Mathf.Min(min, r.bounds.min.y);
    list.Add(new System.ValueTuple<float, string>(min, s.id));
}
return string.Join("\n", list.OrderBy(x => x.Item1).Take(14).Select(x => x.Item1.ToString("F3") + " " + x.Item2));
