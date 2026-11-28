// (Play) The inspection rows for the open build (Builds/Inspection), and the Inspect tab: "rows", "tab" (opens it), "light N" (clicks problem row N).
var cmd = System.IO.File.Exists("Temp/inspect.txt") ? System.IO.File.ReadAllText("Temp/inspect.txt").Trim() : "rows";
if (cmd == "tab") Protobot.Interface.PartsBrowser.ShowInspect();
var rows = Protobot.Builds.Inspection.Rows;
var s = "problems " + Protobot.Builds.Inspection.Problems + "\n";
foreach (var r in rows) s += r.state + " " + r.rule + " " + r.name + ": " + r.text + (r.parts.Count > 0 ? " [" + r.parts.Count + " parts]" : "") + "\n";
return s;
