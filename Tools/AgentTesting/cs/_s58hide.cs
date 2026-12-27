// (Play, building) #58: Temp/s58hide.txt "hide" / "show": takes every string out of the build (Simulate skips it) or puts it back.
var on = System.IO.File.ReadAllText("Temp/s58hide.txt").Trim() == "show";
var n = 0;
foreach (var l in Resources.FindObjectsOfTypeAll<Protobot.Motion.StringLine>()) if (l != null && l.gameObject.scene.IsValid()) { l.gameObject.SetActive(on); n++; }
return (on ? "shown " : "hidden ") + n;
