var v = System.IO.File.ReadAllText("Temp/snapfrom.txt").Trim().Split(',');
var t = System.Type.GetType("Protobot.Interface.ViewSnap, Assembly-CSharp");
var m = t.GetMethod("Snap", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
m.Invoke(null, new object[] { new Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2])) });
return "snapped";
