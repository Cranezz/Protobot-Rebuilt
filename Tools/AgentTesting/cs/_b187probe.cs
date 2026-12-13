// (Play) sets DemoPlayer.Probe to every part's pose plus the angle box / flush state (for "probe" lines in a demo).
Protobot.Builds.DemoPlayer.Probe = () => {
    var sb = new System.Text.StringBuilder();
    foreach (var o in Protobot.PartsManager.FindLoadedObjects())
        if (o != null) sb.Append(o.name + " " + o.transform.position.ToString("F3") + " " + o.transform.eulerAngles.ToString("F1") + " | ");
    sb.Append("typein " + Protobot.Interface.TypeIn.Active + " open " + (Protobot.Tools.RotateRing.Open != null) + " flush " + (Protobot.Tools.FlushTool.Instance != null));
    System.IO.File.AppendAllText("Temp/probe187.txt", sb.ToString() + "\n");
    return sb.ToString();
};
return "probe set";
