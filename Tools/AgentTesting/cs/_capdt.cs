// (Play) Temp/capdt.txt: how many times faster the game runs while stepping (a stepped frame is 1/240 s; captureDeltaTime does nothing there), 1 = normal.
Time.timeScale = float.Parse(System.IO.File.ReadAllText("Temp/capdt.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
return "speed " + Time.timeScale;
