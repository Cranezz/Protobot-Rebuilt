// maps ViewSnap.Pick over the cube's button: F face, E edge, C corner, . nothing; with the face names of a few
var vs = Protobot.Interface.ViewSnap.Instance;
var button = GameObject.Find("Build Canvas").transform.Find("Camera Options/Orbit Button") as RectTransform;
var corners = new Vector3[4]; button.GetWorldCorners(corners);
var canvas = button.GetComponentInParent<Canvas>(); var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
System.Func<Vector3, Vector2> S = w => RectTransformUtility.WorldToScreenPoint(cam, w);
var a = S(corners[0]); var b = S(corners[2]);
var sb = new System.Text.StringBuilder("button " + a + " " + b + "\n");
for (var j = 14; j >= 0; j--) {
  for (var i = 0; i <= 14; i++) {
    var p = new Vector2(Mathf.Lerp(a.x, b.x, i / 14f), Mathf.Lerp(a.y, b.y, j / 14f));
    Vector3 from;
    if (!vs.Pick(p, out from)) { sb.Append('.'); continue; }
    var n = Mathf.Abs(from.x) + Mathf.Abs(from.y) + Mathf.Abs(from.z);
    sb.Append(n == 1 ? (from.x > 0 ? 'R' : from.x < 0 ? 'L' : from.y > 0 ? 'T' : from.y < 0 ? 'B' : from.z > 0 ? 'F' : 'K') : n == 2 ? 'e' : 'c');
  }
  sb.Append('\n');
}
return sb.ToString();
