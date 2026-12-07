var T = typeof(Protobot.Motion.TurnDrag); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
var td = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.TurnDrag>(FindObjectsInactive.Include);
var rt = T.GetField("ringTarget", F).GetValue(null);
var TT = rt.GetType();
var c = (Vector3)TT.GetField("center").GetValue(rt); var ax = (Vector3)TT.GetField("axis").GetValue(rt); var r = (float)TT.GetField("ring").GetValue(rt);
Vector2 sp; var ok = Protobot.Interface.Overlay.ToScreen(c, out sp);
var ov = Protobot.Interface.Overlay.Instance;
var quads = ov == null ? -1 : ((System.Collections.ICollection)typeof(Protobot.Interface.Overlay).GetField("quads", F).GetValue(ov)).Count;
return "td " + (td != null) + " enabled " + (td && td.isActiveAndEnabled) + " pressed " + (T.GetField("pressed", F).GetValue(td) != null) + " dragging " + T.GetField("dragging", F).GetValue(td) + " center " + c.ToString("F2") + " screen " + ok + sp + " ring " + r + " quads " + quads + " frame " + Time.frameCount;
