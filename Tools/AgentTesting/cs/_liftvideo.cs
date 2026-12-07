// (Play) Temp/liftvideo.txt: "begin X,Y,Z" (a hand turn of the shaft nearest that point), "turn STEP COUNT YAW0 YAWSTEP"
// (COUNT frames, each turning STEP degrees and rendering Temp/vid/fNNNN.png), "end".
var a = System.IO.File.ReadAllText("Temp/liftvideo.txt").Trim().Split(' ');
var dom = System.AppDomain.CurrentDomain;
if (a[0] == "begin") {
    var v = a[1].Split(','); var at = new Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2]));
    var all = Protobot.Motion.GearTrain.Current();
    Protobot.Motion.Rotor best = null; var bd = 1e9f;
    foreach (var x in all) { if (x.shaft == null) continue; var d = (x.shaft.transform.position - at).magnitude; if (d < bd) { bd = d; best = x; } }
    var run = Protobot.Motion.MotorRunner.Begin(Protobot.Motion.GearTrain.SystemOf(best, all), null, out var refusal);
    if (run == null) return "refused " + refusal;
    dom.SetData("liftrun", run); dom.SetData("frame", 0);
    var b = new Bounds(); var any = false;
    foreach (var p in Protobot.PartsManager.FindLoadedObjects()) { if (p == null || !p.activeInHierarchy) continue; foreach (var r in p.GetComponentsInChildren<MeshRenderer>()) { if (!r.enabled) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); } }
    dom.SetData("aim", b.center); dom.SetData("dist", b.extents.magnitude * 4.2f);
    return "begun on " + best.shaft.name + best.shaft.transform.position.ToString("F1") + " box " + b.center.ToString("F1") + " " + b.size.ToString("F1");
}
if (a[0] == "cam") { var v = a[1].Split(','); dom.SetData("aim", new Vector3(float.Parse(v[0]), float.Parse(v[1]), float.Parse(v[2]))); dom.SetData("dist", float.Parse(a[2])); dom.SetData("pitch", float.Parse(a[3])); dom.SetData("frame", 0); return "cam set"; }
if (a[0] == "end") { Protobot.Motion.MotorRunner.End(dom.GetData("liftrun") as Protobot.Motion.MotorRunner.Run); return "ended"; }
var runx = dom.GetData("liftrun") as Protobot.Motion.MotorRunner.Run;
float step = float.Parse(a[1]); int count = int.Parse(a[2]); float yaw0 = float.Parse(a[3]); float yawStep = float.Parse(a[4]);
var aim = (Vector3)dom.GetData("aim"); var dist = (float)dom.GetData("dist"); var frame = (int)dom.GetData("frame");
var cam = Camera.main; int W = 1280, H = 720;
var oldPos = cam.transform.position; var oldRot = cam.transform.rotation; var oldOrtho = cam.orthographic; var oldFov = cam.fieldOfView;
var rt = new RenderTexture(W, H, 24); rt.antiAliasing = 4;
var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
var got = 0f;
for (var i = 0; i < count; i++) {
    if (step != 0f) got += Protobot.Motion.MotorRunner.Apply(runx, step);
    var dir = Quaternion.Euler(dom.GetData("pitch") == null ? 22f : (float)dom.GetData("pitch"), yaw0 + yawStep * i, 0f) * Vector3.forward;
    cam.orthographic = false; cam.fieldOfView = 30f;
    cam.transform.position = aim - dir * dist; cam.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
    cam.ResetProjectionMatrix(); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
    System.IO.File.WriteAllBytes("Temp/vid/f" + frame.ToString("D4") + ".png", tex.EncodeToPNG());
    frame++;
}
dom.SetData("frame", frame);
rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
cam.transform.position = oldPos; cam.transform.rotation = oldRot; cam.orthographic = oldOrtho; cam.fieldOfView = oldFov;
return "frames " + frame + " turned " + got.ToString("F1") + " " + Protobot.Motion.MotorRunner.LoopInfo;
