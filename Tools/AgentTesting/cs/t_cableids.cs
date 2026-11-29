var g = Protobot.PartsManager.GetPartType("VXSENSORS").GetComponent<Protobot.PartGenerator>();
return string.Join("\n", g.GetParam1Options());
