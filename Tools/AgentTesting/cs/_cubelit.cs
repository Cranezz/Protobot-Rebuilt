var vs = Protobot.Interface.ViewSnap.Instance;
var v = System.IO.File.ReadAllText("Temp/cubelit.txt").Trim().Split(',');
typeof(Protobot.Interface.ViewSnap).GetMethod("Highlight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(vs, new object[] { new Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2])) });
return "lit";
