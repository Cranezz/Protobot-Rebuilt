UnityEngine.PlayerPrefs.SetInt("V2.CadImport.Joining", int.Parse(System.IO.File.ReadAllText("Temp/joining.txt").Trim()));
return "joining " + UnityEngine.PlayerPrefs.GetInt("V2.CadImport.Joining");
