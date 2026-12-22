var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
var t = typeof(Protobot.Motion.Sandbox);
var inst = t.GetField("instance", bf).GetValue(null);
var bodyOf = (System.Collections.IDictionary)t.GetField("bodyOf", bf).GetValue(inst);
System.Func<System.Collections.IDictionary, GameObject, object> dynamicRb = (d, g) => { var v = d[g]; return v.GetType().GetField("rb", bf | System.Reflection.BindingFlags.Public).GetValue(v); };
var s = "";
foreach (var claw in UnityEngine.Object.FindObjectsByType<Protobot.Motion.ClawMotion>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    s += claw.name + " active " + claw.gameObject.activeInHierarchy + " body " + bodyOf.Contains(claw.gameObject) + " fingers";
    foreach (var f in claw.Fingers) s += " " + (f == null ? "null" : f.name + " " + ((dynamicRb(bodyOf, f.gameObject)) == dynamicRb(bodyOf, claw.gameObject) ? "same body" : "own body"));
}
return s;
