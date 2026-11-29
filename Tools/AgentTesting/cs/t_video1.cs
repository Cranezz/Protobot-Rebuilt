// VideoWriter on its own: 60 frames (2 s) of a red bar moving across a blue-to-green background, 1280 x 720, to
// Temp/video1.mp4. Returns the time taken and the file size.
var w = 1280; var h = 720;
var path = System.IO.Path.GetFullPath("Temp/video1_" + System.DateTime.Now.Ticks + ".mp4");
var watch = System.Diagnostics.Stopwatch.StartNew();
var video = new Protobot.Builds.VideoWriter(path, w, h, 30);
var data = new byte[w * h * 4];
for (var f = 0; f < 60; f++) {
    for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++) {
            var i = (y * w + x) * 4;
            var bar = System.Math.Abs(x - f * 20) < 40;
            data[i] = (byte)(bar ? 230 : 20);
            data[i + 1] = (byte)(bar ? 30 : y * 255 / h);          // green grows upward (rows are bottom first)
            data[i + 2] = (byte)(bar ? 30 : 255 - y * 255 / h);
            data[i + 3] = 255;
        }
    video.Add(data);
}
video.Finish();
return path + ": frames 60 in " + watch.ElapsedMilliseconds + " ms, " + new System.IO.FileInfo(path).Length + " bytes";
