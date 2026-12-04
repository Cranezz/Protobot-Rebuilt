// Play: writes the open build as an OBJ (one group per part, millimetres) to Temp/cadexport.txt's path.
var path = System.IO.File.ReadAllText("Temp/cadexport.txt").Trim();
var t = typeof(Protobot.Builds.ModelExport);
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var shapes = t.GetMethod("Gather", flags).Invoke(null, new object[] { null });
var tris = t.GetMethod("WriteObj", flags).Invoke(null, new object[] { path, shapes, 25.4f });
return "wrote " + tris + " triangles to " + path;
