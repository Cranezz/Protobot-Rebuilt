var n = System.IO.File.ReadAllText("Temp/setbuild.txt").Trim();
System.IO.File.WriteAllText("Assets/ProtobotRebuilt/Resources/Version/build.txt", n);
UnityEditor.PlayerSettings.bundleVersion = "2.0 Beta 3 build " + n;
UnityEditor.AssetDatabase.SaveAssets();
return System.IO.File.ReadAllText("Assets/ProtobotRebuilt/Resources/Version/build.txt") + " / " + UnityEditor.PlayerSettings.bundleVersion;
