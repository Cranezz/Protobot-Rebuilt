// (Play) loads a build as the recovery question does and reads the name in the top bar in the same call
var m = UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>(); var data = Protobot.Builds.BuildFile.Read(System.IO.Path.GetFullPath("Temp/pt/chain_57.pbb")); var r = "";
foreach (var p in new[] { System.IO.Path.GetFullPath("Temp/pt/My robot.pbb"), null }) { Protobot.PartsManager.DestroyLoadedObjects(); m.LoadRecovered(data, p); var t = UnityEngine.Object.FindAnyObjectByType<Protobot.UI.BuildNameText>(FindObjectsInactive.Include); r += (p == null ? "never saved: " : "saved before: ") + t.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(x => x.text).Concat(t.GetComponentsInChildren<UnityEngine.UI.Text>(true).Select(x => x.text)).FirstOrDefault() + "\n"; }
return r;
