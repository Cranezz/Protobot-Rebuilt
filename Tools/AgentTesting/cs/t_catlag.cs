// (Play) times the parts panel's category switch: each category twice (first = cold, second = warm), ms
var pb = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.PartsBrowser>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
pb.GetType().GetMethod("SetTab", flags).Invoke(pb, new object[] { 0 });
var set = pb.GetType().GetMethod("SetCategory", flags);
var sb = new System.Text.StringBuilder();
for (var pass = 0; pass < 2; pass++)
    for (var i = 0; i < 8; i++) {
        var w = System.Diagnostics.Stopwatch.StartNew();
        set.Invoke(pb, new object[] { i });
        Canvas.ForceUpdateCanvases();
        sb.Append(i + ":" + w.ElapsedMilliseconds + " ");
    }
return sb.ToString();
