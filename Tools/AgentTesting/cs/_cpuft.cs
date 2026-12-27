// (Play, a build open) processor time per stepped frame on Very Low (all of the editor's threads, waiting for the screen not counted:
// t_batch's "ft" jumps between 0.8, 3.4 and 14 ms with that wait). 8 rounds of 60 frames: the median and the range.
var before = Protobot.GraphicsQuality.GraphicsSettingsManager.Current.Clone(); var low = before.Clone(); low.SetQualityFromPreset(Protobot.GraphicsQuality.GraphicsPreset.VeryLow);
Protobot.GraphicsQuality.GraphicsSettingsManager.Apply(low, false);
var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor").GetMethod("Frames"); pt.Invoke(null, new object[] { 20 });
var all = new List<double>(); var me = System.Diagnostics.Process.GetCurrentProcess();
for (var k = 0; k < 8; k++) { me.Refresh(); var a = me.TotalProcessorTime.TotalMilliseconds; pt.Invoke(null, new object[] { 60 }); me.Refresh(); all.Add((me.TotalProcessorTime.TotalMilliseconds - a) / 60); }
Protobot.GraphicsQuality.GraphicsSettingsManager.Apply(before, false); UnityEditor.EditorApplication.isPaused = false;
all.Sort(); return "cpu ms/frame median " + ((all[3] + all[4]) / 2).ToString("F2") + " range " + all[0].ToString("F2") + ".." + all[7].ToString("F2");
