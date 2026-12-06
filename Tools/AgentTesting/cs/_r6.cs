// Render the open build from YAW PITCH DIST to Temp/NAME.png (Temp/r6.txt: NAME YAW PITCH DIST), aimed at the parts' middle.
var cmd = System.IO.File.ReadAllText("Temp/r6.txt").Trim().Split(' ');
var b = new UnityEngine.Bounds(); bool any = false;
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) { if (p == null || !p.activeInHierarchy) continue; foreach (var r in p.GetComponentsInChildren<UnityEngine.MeshRenderer>()) { if (!r.enabled) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); } }
var aim = cmd.Length > 6 ? new UnityEngine.Vector3(float.Parse(cmd[4]), float.Parse(cmd[5]), float.Parse(cmd[6])) : b.center;
float yaw = float.Parse(cmd[1]), pitch = float.Parse(cmd[2]), dist = float.Parse(cmd[3]);
int W = 1200, H = 900;
var cam = UnityEngine.Camera.main;
var oldPos = cam.transform.position; var oldRot = cam.transform.rotation; var oldOrtho = cam.orthographic; var oldFov = cam.fieldOfView;
var dir = UnityEngine.Quaternion.Euler(pitch, yaw, 0f) * UnityEngine.Vector3.forward;
cam.orthographic = false; cam.fieldOfView = 30f;
cam.transform.position = aim - dir * dist; cam.transform.rotation = UnityEngine.Quaternion.LookRotation(dir, UnityEngine.Vector3.up);
var rt = new UnityEngine.RenderTexture(W, H, 24); rt.antiAliasing = 4;
cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes("Temp/" + cmd[0] + ".png", tex.EncodeToPNG());
rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
cam.transform.position = oldPos; cam.transform.rotation = oldRot; cam.orthographic = oldOrtho; cam.fieldOfView = oldFov;
return "rendered " + cmd[0] + " box " + b.center + " size " + b.size;
