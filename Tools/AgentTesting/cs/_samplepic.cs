// (Play) A see-through picture of the open build for Resources/Samples/Pictures: Temp/samplepic.txt = the file's name.
var name = System.IO.File.ReadAllText("Temp/samplepic.txt").Trim();
var folder = "Assets/ProtobotRebuilt/Resources/Samples/Pictures";
System.IO.Directory.CreateDirectory(folder);
var rt = Protobot.Interface.PageStyle.Picture(new Vector3(-0.8f, 0.55f, 1f), false, new Color(0f, 0f, 0f, 0f), 1280, 800);
var old = RenderTexture.active; RenderTexture.active = rt;
var t = new Texture2D(1280, 800, TextureFormat.RGBA32, false);
t.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0); t.Apply(); RenderTexture.active = old;
// half size, averaged (smoother edges)
var px = t.GetPixels(); var o = new Color[640 * 400];
for (int y = 0; y < 400; y++) for (int x = 0; x < 640; x++) {
    Color c = Color.clear; float a = 0;
    for (int k = 0; k < 4; k++) { var p = px[(y * 2 + k / 2) * 1280 + x * 2 + k % 2]; c.r += p.r * p.a; c.g += p.g * p.a; c.b += p.b * p.a; a += p.a; }
    o[y * 640 + x] = a > 0 ? new Color(c.r / a, c.g / a, c.b / a, a / 4f) : Color.clear;
}
var s = new Texture2D(640, 400, TextureFormat.RGBA32, false); s.SetPixels(o); s.Apply();
System.IO.File.WriteAllBytes(folder + "/" + name + ".png", s.EncodeToPNG());
UnityEngine.Object.Destroy(t); UnityEngine.Object.Destroy(s); rt.Release();
var b = Protobot.Interface.PageStyle.RobotBounds();
return name + " " + b.Value.size + " motors " + Protobot.Motion.MotorDrive.Live().Count + " sides " + string.Join("", Protobot.Motion.MotorDrive.Live().Select(m => Protobot.Motion.Controls.Side(m.gameObject)));
