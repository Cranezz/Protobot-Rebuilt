// (Play, #39's build open, not simulating) what the first opening after entering Play sometimes did: every tie end on a chain is
// handed to the sprocket nearest it, and the tie is told its build was just opened. A few frames later it must hold the chain again.
var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var n = 0;
foreach (var z in Protobot.Motion.ZipTie.All) {
    if (Protobot.Extensions.IsDeleted(z.gameObject)) continue;
    var hit = false;
    foreach (var p in z.posts) {
        if (p.part == null || p.part.GetComponent<Protobot.Motion.ChainLoop>() == null) continue;
        var c = p.Center; GameObject best = null; var d = 99f;
        foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None))
            if (Protobot.Motion.ChainFamily.ForSprocket(s.gameObject) != null && Vector3.Distance(s.transform.position, c) < d) { d = Vector3.Distance(s.transform.position, c); best = s.gameObject; }
        p.part = best; p.local = best.transform.InverseTransformPoint(c); n++; hit = true;
    }
    if (hit) { z.GetType().GetField("loadedAt", BF).SetValue(z, Time.frameCount); z.GetType().GetField("looks", BF).SetValue(z, 0); }
}
return n + " ends handed to sprockets";
