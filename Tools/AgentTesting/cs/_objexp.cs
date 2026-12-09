// (Play) #22: writes the open build as OBJ+MTL to Temp/objtest/robot.obj (ModelExport's own writer).
var T = typeof(Protobot.Builds.ModelExport);
var bf = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var shapes = T.GetMethod("Gather", bf).Invoke(null, new object[] { null });
System.IO.Directory.CreateDirectory("Temp/objtest");
var path = System.IO.Path.GetFullPath("Temp/objtest/robot.obj");
var tris = T.GetMethod("WriteObj", bf).Invoke(null, new object[] { path, shapes, 25.4f });
return "triangles " + tris + " -> " + path;
