var t = typeof(Protobot.Motion.Sandbox);
var inst = t.GetField("instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
var trains = (System.Collections.IList)t.GetField("trains", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(inst);
var s = "trains " + trains.Count;
foreach (var tr in trains) {
    var tt = tr.GetType();
    var motors = (System.Collections.IList)tt.GetField("motors").GetValue(tr);
    s += " | motors " + string.Join(",", motors.Cast<object>().Select(m => { var mm = (Protobot.Motion.MotorDrive)m.GetType().GetField("Item1").GetValue(m); return Protobot.Motion.Controls.GivenName(mm.gameObject) + " cmd " + mm.Command.ToString("F2") + " lvl " + mm.Level.ToString("F2"); }));
    s += " fields " + string.Join(",", tt.GetFields().Where(f => f.FieldType == typeof(bool) || f.FieldType == typeof(float)).Select(f => f.Name + "=" + f.GetValue(tr)));
}
return s;
