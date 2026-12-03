// (Play) Temp/partcheck.txt: "run" (every part) or "run FILTER" (ids containing it) starts Builds.PartChecker; "state" = progress.
var cmd = System.IO.File.Exists("Temp/partcheck.txt") ? System.IO.File.ReadAllText("Temp/partcheck.txt").Trim() : "state";
if (cmd.StartsWith("run")) {
    var filter = cmd.Length > 4 ? cmd.Substring(4) : null;
    Protobot.Builds.PartChecker.Run(filter);
    return "started " + (filter ?? "every part");
}
return (Protobot.Builds.PartChecker.Running ? "running " : "idle ") + Protobot.Builds.PartChecker.Progress + " | report " + Protobot.Builds.PartChecker.ReportPath;
