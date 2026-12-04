var sb = new System.Text.StringBuilder();
foreach (var r in Protobot.Motion.MechanismCheck.All()) sb.Append(r.kind + " " + r.verdict + ": " + r.summary + " || ");
var systems = Protobot.Motion.GearTrain.Current();
return sb + " trains " + (systems == null ? "?" : systems.GetType().Name);
