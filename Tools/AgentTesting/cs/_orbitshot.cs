var cam = GameObject.Find("Orbit Camera").GetComponent<Camera>();
var rt = cam.targetTexture;
var prev = RenderTexture.active; RenderTexture.active = rt;
cam.Render();
var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
RenderTexture.active = prev;
System.IO.File.WriteAllBytes("Temp/orbit.png", tex.EncodeToPNG());
var o = GameObject.Find("Orbit UI").transform;
var sb = new System.Text.StringBuilder();
foreach (Transform t in o) {
    var r = t as RectTransform;
    if (r == null) continue;
    sb.Append(t.name + " size " + r.rect + " pivot " + r.pivot + " localPos " + r.localPosition + " localRot " + r.localEulerAngles + " localScale " + r.localScale + "\n");
}
return sb.ToString();
