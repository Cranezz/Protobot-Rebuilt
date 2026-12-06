var on = System.IO.File.ReadAllText("Temp/rolloff.txt").Trim() == "on";
foreach (var r in Protobot.Motion.BandRoller.All.ToArray()) r.gameObject.SetActive(on);
var objs = UnityEngine.Resources.FindObjectsOfTypeAll<Protobot.Motion.BandRoller>().Where(r => r.gameObject.scene.IsValid()).ToList();
foreach (var r in objs) r.gameObject.SetActive(on);
return "rollers active " + on + " (" + objs.Count + ")";
