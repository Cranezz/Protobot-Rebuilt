// (Play) the cross-members' and uprights' boxes and a few holes
var sb = new System.Text.StringBuilder();
foreach (var p in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.id == "CCHL-1x2-15")) {
    var r = p.GetComponentsInChildren<Renderer>(); var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds);
    var hs = p.GetComponentsInChildren<Protobot.HoleCollider>(true).Select(h => h.transform.position).ToList();
    sb.AppendLine("box " + b.min.ToString("F2") + ".." + b.max.ToString("F2") + " holes y " + string.Join(",", hs.Select(h => h.y.ToString("F2")).Distinct().Take(6)) + " x " + string.Join(",", hs.Select(h => h.x.ToString("F2")).Distinct().OrderBy(x => x).Take(5)) + " z " + string.Join(",", hs.Select(h => h.z.ToString("F2")).Distinct().Take(5)));
}
return sb.ToString();
