var sb = new System.Text.StringBuilder();
foreach (var inp in UnityEngine.Object.FindObjectsByType<Protobot.MousePivotCameraInput>(UnityEngine.FindObjectsSortMode.None)) {
  var t = typeof(Protobot.MousePivotCameraInput); var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
  System.Func<string, string> ev = (n) => { var d = t.GetField(n, bf).GetValue(inp) as System.Delegate; return d == null ? "null" : d.GetInvocationList().Length.ToString(); };
  sb.AppendLine(inp.name + " orbit " + ev("updateOrbit") + " pan " + ev("updatePan") + " zoom " + ev("updateZoom") + " panSens " + t.GetField("panSensitivity", bf).GetValue(inp) + " zoomSens " + t.GetField("zoomSensitvity", bf).GetValue(inp));
}
var cam = Protobot.PivotCamera.Main;
sb.AppendLine("main " + cam.name + " cam " + cam.camera.name + " local " + cam.camera.transform.localPosition.ToString("F3"));
cam.ZoomControl(0.5f); DG.Tweening.DOTween.CompleteAll();
sb.AppendLine("after zoom " + cam.camera.transform.localPosition.ToString("F3"));
cam.PanControl(new UnityEngine.Vector2(0, 0.5f)); DG.Tweening.DOTween.CompleteAll();
sb.AppendLine("after pan " + cam.transform.position.ToString("F3"));
return sb.ToString();
