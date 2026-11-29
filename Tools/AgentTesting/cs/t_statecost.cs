// (Play, a build open) each StateSystem.OnChangeState listener's cost on this build (ms), and the other per-change work.
var sb = new System.Text.StringBuilder();
var d = Protobot.StateSystems.StateSystem.OnChangeState;
if (d == null) return "no listeners";
foreach (var h in d.GetInvocationList()) {
    var w = System.Diagnostics.Stopwatch.StartNew();
    try { h.DynamicInvoke(); } catch (System.Exception e) { sb.Append("  (threw " + e.GetType().Name + ")\n"); }
    var target = h.Target != null ? h.Target.GetType().FullName : "static";
    sb.Append(w.Elapsed.TotalMilliseconds.ToString("0.0").PadLeft(8) + " ms  " + h.Method.DeclaringType.FullName + "." + h.Method.Name + "  (" + target + ")\n");
}
return sb.ToString();
