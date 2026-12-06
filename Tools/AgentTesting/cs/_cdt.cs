Time.captureDeltaTime = float.Parse(System.IO.File.ReadAllText("Temp/cdt.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture); return "captureDeltaTime " + Time.captureDeltaTime;
