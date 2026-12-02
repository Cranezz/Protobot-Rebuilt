// how far each light body has moved relative to the chassis since the run began (its startInverse)
var sb = Protobot.Motion.Sandbox.Instance;
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var bodies = (System.Collections.IList)typeof(Protobot.Motion.Sandbox).GetField("bodies", bf).GetValue(sb);
Matrix4x4 chassisNow = Matrix4x4.identity, chassisStartInv = Matrix4x4.identity;
foreach (var b in bodies) { var rb = (Rigidbody)b.GetType().GetField("rb").GetValue(b); if (rb != null && rb.mass > 2f) { chassisNow = Matrix4x4.TRS(rb.position, rb.rotation, Vector3.one); chassisStartInv = (Matrix4x4)b.GetType().GetField("startInverse").GetValue(b); } }
var o = "";
foreach (var b in bodies) {
    var rb = (Rigidbody)b.GetType().GetField("rb").GetValue(b);
    if (rb == null || rb.mass > 2f) continue;
    var startInv = (Matrix4x4)b.GetType().GetField("startInverse").GetValue(b);
    // body's pose relative to the chassis now vs at start
    var relNow = chassisNow.inverse * Matrix4x4.TRS(rb.position, rb.rotation, Vector3.one);
    var relStart = chassisStartInv * startInv.inverse;
    var d = relStart.inverse * relNow;
    var ang = Quaternion.Angle(Quaternion.identity, d.rotation);
    if (rb.mass > 0.05f) o += "body m " + rb.mass.ToString("F3") + " moved " + ((Vector3)d.GetColumn(3)).magnitude.ToString("F3") + "\" turned " + ang.ToString("F1") + " deg\n";
}
return o;
