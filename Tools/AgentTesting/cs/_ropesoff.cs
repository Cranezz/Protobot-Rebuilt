// Temp/ropesoff.txt "off" hides every string (before Simulate), "on" shows them.
var on = System.IO.File.ReadAllText("Temp/ropesoff.txt").Trim() != "off";
var n = 0;
foreach (var s in Resources.FindObjectsOfTypeAll<Protobot.Motion.StringLine>()) { if (s.gameObject.scene.IsValid()) { s.gameObject.SetActive(on); n++; } }
return n + " strings " + (on ? "on" : "off");
