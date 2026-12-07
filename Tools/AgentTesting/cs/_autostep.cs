// (Play) steps Play frames from the editor's own update while Unity is in the background (Temp/autostep.txt on|off)
var on = System.IO.File.ReadAllText("Temp/autostep.txt").Trim() == "on";
var key = "AutoStepHook";
var store = AppDomain.CurrentDomain;
var old = store.GetData(key) as EditorApplication.CallbackFunction;
if (old != null) { EditorApplication.update -= old; store.SetData(key, null); }
if (on) {
    EditorApplication.CallbackFunction f = () => { if (EditorApplication.isPlaying) { EditorApplication.isPaused = true; EditorApplication.Step(); } };
    EditorApplication.update += f; store.SetData(key, f);
}
return "autostep " + on + " frame " + Time.frameCount;
