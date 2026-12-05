// Play: track pad gestures (issue #15). Temp/trackpad.txt: "x y [ctrl] [shift] [mode N]": feeds that scroll (notches) for
// one frame through MousePivotCameraInput.TestScroll and returns the camera's orbit/pan/zoom before and after.
var a = System.IO.File.ReadAllText("Temp/trackpad.txt").Trim().Split(' ');
var cam = Protobot.PivotCamera.Main;
System.Func<string> Pose = () => "rot " + cam.orbitRot.ToString("F1") + " pos " + cam.transform.position.ToString("F2") + " dist " + cam.focusDistance.ToString("F2");
var before = Pose();
for (var i = 2; i < a.Length; i++) if (a[i] == "mode") Protobot.MousePivotCameraInput.TrackPad = (Protobot.MousePivotCameraInput.TrackPadMode)int.Parse(a[i + 1]);
Protobot.MousePivotCameraInput.TestCtrl = System.Array.IndexOf(a, "ctrl") >= 0;
Protobot.MousePivotCameraInput.TestShift = System.Array.IndexOf(a, "shift") >= 0;
var n = new UnityEngine.Vector2(float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture));
var input = UnityEngine.Object.FindAnyObjectByType<Protobot.MousePivotCameraInput>();
var isPad = Protobot.MousePivotCameraInput.IsTrackPad(n);
Protobot.MousePivotCameraInput.TestScroll = n;
var m = typeof(Protobot.MousePivotCameraInput).GetMethod("TrackPadScroll", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var handled = (bool)m.Invoke(input, null);
Protobot.MousePivotCameraInput.TestScroll = null; Protobot.MousePivotCameraInput.TestCtrl = false; Protobot.MousePivotCameraInput.TestShift = false;
DG.Tweening.DOTween.CompleteAll();
return "mode " + Protobot.MousePivotCameraInput.TrackPad + " seen " + Protobot.MousePivotCameraInput.TrackPadSeen + " pad " + isPad + " handled " + handled + "\n before " + before + "\n after  " + Pose();
