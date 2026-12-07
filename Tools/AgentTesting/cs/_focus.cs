var v = System.IO.File.ReadAllText("Temp/focus.txt").Trim().Split(',');
Protobot.PivotCamera.Main.MoveFocusPosition(new Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2])));
return "focus";
