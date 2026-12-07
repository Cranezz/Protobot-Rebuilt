// draws a big red disc in the overlay middle for 3 s of frames (editor update hook) to check pictures show the overlay
var key = "OvTestHook"; var store = AppDomain.CurrentDomain;
var old = store.GetData(key) as UnityEngine.Camera.CameraCallback;
if (old != null) { UnityEngine.Camera.onPreCull -= old; store.SetData(key, null); }
if (System.IO.File.ReadAllText("Temp/ovtest.txt").Trim() == "on") {
  UnityEngine.Camera.CameraCallback f = c => { if (Protobot.Interface.Overlay.Instance == null) return; Protobot.Interface.Overlay.Begin(); Protobot.Interface.Overlay.Disc(new Vector2(960, 540), 80, Color.red); };
  UnityEngine.Camera.onPreCull += f; store.SetData(key, f);
}
return "ok";
