// Play: the motion parts test build (Editor/MotionShowcase). Temp/showcase.txt: "build" (clears the build first),
// "finish" (after ~45 s unpaused: screws connect), "save" (Sample Builds/Motion Parts Test.pbb).
var cmd = System.IO.File.Exists("Temp/showcase.txt") ? System.IO.File.ReadAllText("Temp/showcase.txt").Trim() : "build";
if (cmd == "build") {
  var launch = GameObject.Find("Launch Canvas");
  if (launch != null) foreach (var b in launch.GetComponentsInChildren<UnityEngine.UI.Button>(true)) if (b.name == "Close Button" && b.transform.parent.name == "Splash Screen" && b.gameObject.activeInHierarchy) b.onClick.Invoke();
  Protobot.PartsManager.DestroyLoadedObjects();
  return "built\n" + Protobot.EditorTools.MotionShowcase.Build(Vector3.zero);
}
if (cmd == "finish") return Protobot.EditorTools.MotionShowcase.Finish();
if (cmd == "save") {
  var path = System.IO.Path.GetFullPath("Sample Builds/Motion Parts Test.pbb");
  var data = Protobot.Builds.SceneBuild.ToBuildData();
  Protobot.Builds.BuildFile.Write(path, data);
  return "saved " + data.parts.Length + " parts to " + path + " (" + new System.IO.FileInfo(path).Length / 1024 + " KB)";
}
return "?";
