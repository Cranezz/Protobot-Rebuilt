// (Play) opens a build exactly as File > Open does (BuildsManager.AttemptLoad; t_openfile.cs opens it as a recovered copy, which
// always counts as unsaved). Temp/openfile.txt = the full path of a COPY (autosave writes to it).
var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
var path = System.IO.File.ReadAllText("Temp/openfile.txt").Trim(); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var m = UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>(); var T = typeof(Protobot.Builds.BuildsManager);
Protobot.PartsManager.DestroyLoadedObjects(); m.buildPath = "";   // (nothing open: no save question)
var data = Protobot.Builds.BuildsManager.ParsePath(path); if (data == null) return "can't read " + path;
T.GetField("skipRecoveryCheck", BF).SetValue(m, true); m.AttemptLoad(data, path); T.GetField("skipRecoveryCheck", BF).SetValue(m, false);
return "opened parts " + data.parts.Length + " as " + System.IO.Path.GetFileName(m.buildPath);
