// (Play, Notebook > Build instructions open: t_instr.cs open) the build video. Temp/video2.txt:
// "make SECONDS CAMERA CLEAR SEE HD [MOV]" (MOV 1: the .mov writer on Windows too; seconds a step, camera 0 still / 1 follow / 2 orbit, clear view 0/1, see-through 0/1,
// hd 0/1) starts it, "dialog" opens the Save video window, "state" (also the steps where the camera turned / parts went
// see-through).
var cmd = System.IO.File.ReadAllText("Temp/video2.txt").Trim().Split(' ');
var t = typeof(Protobot.Interface.NotebookPage);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var sf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
if (page == null) return "no page";
if (cmd[0] == "make") {
    t.GetProperty("VideoSeconds", sf).SetValue(null, float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture));
    t.GetProperty("VideoCamera", sf).SetValue(null, int.Parse(cmd[2]));
    t.GetProperty("VideoClearView", sf).SetValue(null, cmd[3] == "1");
    t.GetProperty("VideoSeeThrough", sf).SetValue(null, cmd[4] == "1");
    t.GetProperty("VideoFullHd", sf).SetValue(null, cmd[5] == "1");
    Protobot.Builds.VideoFile.ForceMov = cmd.Length > 6 && cmd[6] == "1";
    page.StartCoroutine((System.Collections.IEnumerator)t.GetMethod("MakeVideo", bf).Invoke(page, null));
}
if (cmd[0] == "dialog") t.GetMethod("VideoDialog", bf).Invoke(page, null);
var steps = (System.Collections.IList)t.GetMethod("VideoSteps", bf).Invoke(page, null);
var status = (TMPro.TextMeshProUGUI)t.GetField("exportStatus", bf).GetValue(page);
return "video steps " + steps.Count + " exporting " + t.GetField("exporting", bf).GetValue(page) + " status '" + (status != null ? status.text : "")
    + "' turned " + t.GetField("videoTurned", bf).GetValue(page) + " seethrough " + t.GetField("videoGhosted", bf).GetValue(page) + " frame " + UnityEngine.Time.frameCount;
