return string.Join(" | ", Protobot.Motion.Sandbox.SimClaws().Select(c => "target " + c.target.ToString("0.0") + " shown " + c.shown.ToString("0.0")));
