var c = UnityEngine.Object.FindObjectsByType<Protobot.Motion.ClawMotion>(FindObjectsSortMode.None).First();
c.enabled = System.IO.File.ReadAllText("Temp/clawoff.txt").Trim() == "on";
return "claw motion enabled " + c.enabled;
