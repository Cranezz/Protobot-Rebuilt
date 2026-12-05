var h = UnityEngine.Object.FindObjectsByType<Protobot.Motion.BatteryHold>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
h.enabled = System.IO.File.ReadAllText("Temp/holdtoggle.txt").Trim() == "on";
return "battery hold " + h.enabled;
