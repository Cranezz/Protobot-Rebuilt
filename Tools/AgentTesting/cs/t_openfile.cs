// (Play) opens a build file as File > Open does, its path kept so saving and autosave go back to it: Temp/openfile.txt =
// the full path. (Test on a copy of someone's file: autosave writes to the path.)
var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
var path = System.IO.File.ReadAllText("Temp/openfile.txt").Trim();
var m = UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>();
Protobot.PartsManager.DestroyLoadedObjects();
var data = Protobot.Builds.BuildFile.Read(path);
m.LoadRecovered(data, path);   // (the path and its saved copy set, as opening does: autosave compares with it)
return "opened " + path + ": parts " + data.parts.Length;
