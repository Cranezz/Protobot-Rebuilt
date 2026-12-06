// (Play) Release thumbnail pictures (Temp/thumb.txt):
//   "dress" — the open build wears a showy loadout, skins and charms (only in memory: the player's loadout is backed up
//             to Temp/thumb_loadout.txt and "undress" puts it back; nothing is sent to the server)
//   "undress"
//   "render NAME YAW PITCH DIST W H [FOV] [UP]" — the main camera onto the robot (where the simulation has it) to
//             Temp/NAME.png; UP lifts the aim point (inches)
//   "where" — the robot's middle now
var cmd = System.IO.File.ReadAllText("Temp/thumb.txt").Trim().Split(' ');
System.Func<UnityEngine.Vector3> Middle = () => {
    var parts = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None).Where(s => s.gameObject.activeInHierarchy && s.GetComponent<UnityEngine.Renderer>() != null).ToList();
    var sum = UnityEngine.Vector3.zero; var n = 0;
    foreach (var s in parts) { var c = s.GetComponent<UnityEngine.Renderer>().bounds.center; sum += Protobot.Motion.Sandbox.Running ? Protobot.Motion.Sandbox.SimPoint(s.gameObject, c) : c; n++; }
    return n > 0 ? sum / n : UnityEngine.Vector3.zero;
};
if (cmd[0] == "dress") {
    if (!System.IO.File.Exists("Temp/thumb_loadout.txt")) System.IO.File.WriteAllText("Temp/thumb_loadout.txt", UnityEngine.PlayerPrefs.GetString("V2.Cosmetics.Loadout", ""));
    var wear = new[] { "hat.crown", "neon.cyan", "trail.rainbow", "aura.gold", "glow.purple", "plate.galaxy" };
    var skins = new[] { "finish.carbon", "finish.holo", "finish.galaxy", "color.red" };
    foreach (var id in wear.Concat(skins).Concat(new[] { "charm.duck", "charm.trophy", "charm.dice" })) Protobot.Online.Cosmetics.Owned.Add(id);
    foreach (var id in skins) Protobot.Online.Cosmetics.Counts[id] = 999;
    UnityEngine.PlayerPrefs.SetString("V2.Cosmetics.Loadout", string.Join(",", wear));
    var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None).Where(s => s.gameObject.activeInHierarchy && s.id != null).ToList();
    int n = 0;
    foreach (var s in all) {
        Protobot.Online.Cosmetics.Item skin = null;
        if (s.id.StartsWith("CCHL") || s.id.StartsWith("ANGL")) skin = Protobot.Online.Cosmetics.Find("finish.carbon");
        else if (s.id.StartsWith("PLTE")) skin = Protobot.Online.Cosmetics.Find("finish.galaxy");
        else if (s.id.StartsWith("MOTR")) skin = Protobot.Online.Cosmetics.Find("color.red");
        if (skin != null && Protobot.Online.PartSkins.Apply(s.gameObject, new[] { 0 }, skin)) n++;
    }
    var tower = all.Where(s => s.id.StartsWith("CCHL")).OrderByDescending(s => s.GetComponent<UnityEngine.Renderer>().bounds.max.y).FirstOrDefault();
    var hung = "";
    if (tower != null) {
        var b = tower.GetComponent<UnityEngine.Renderer>().bounds;
        Protobot.Online.PartCharms.Hang(tower.gameObject, Protobot.Online.Cosmetics.Find("charm.duck"), tower.transform.InverseTransformPoint(new UnityEngine.Vector3(b.center.x, b.max.y - 3f, b.max.z + 0.1f)));
        Protobot.Online.PartCharms.Hang(tower.gameObject, Protobot.Online.Cosmetics.Find("charm.trophy"), tower.transform.InverseTransformPoint(new UnityEngine.Vector3(b.center.x, b.max.y - 7f, b.max.z + 0.1f)));
        hung = " charms on " + tower.id;
    }
    return "dressed: loadout " + Protobot.Online.Cosmetics.Loadout + ", skins on " + n + " parts" + hung;
}
if (cmd[0] == "undress") {
    if (System.IO.File.Exists("Temp/thumb_loadout.txt")) { UnityEngine.PlayerPrefs.SetString("V2.Cosmetics.Loadout", System.IO.File.ReadAllText("Temp/thumb_loadout.txt")); System.IO.File.Move("Temp/thumb_loadout.txt", "Temp/thumb_loadout_used_" + System.DateTime.Now.Ticks + ".txt"); }
    UnityEngine.PlayerPrefs.Save();
    _ = Protobot.Online.Cosmetics.Refresh();
    return "loadout back: " + UnityEngine.PlayerPrefs.GetString("V2.Cosmetics.Loadout", "");
}
if (cmd[0] == "where") return "middle " + Middle();
if (cmd[0] == "render") {
    System.Func<int, float> F = i => float.Parse(cmd[i], System.Globalization.CultureInfo.InvariantCulture);
    var aim = Middle() + UnityEngine.Vector3.up * (cmd.Length > 8 ? F(8) : 0f);
    float yaw = F(2), pitch = F(3), dist = F(4);
    int W = int.Parse(cmd[5]), H = int.Parse(cmd[6]);
    var cam = UnityEngine.Camera.main;
    var oldPos = cam.transform.position; var oldRot = cam.transform.rotation; var oldOrtho = cam.orthographic; var oldFov = cam.fieldOfView;
    var dir = UnityEngine.Quaternion.Euler(pitch, yaw, 0f) * UnityEngine.Vector3.forward;
    cam.orthographic = false; cam.fieldOfView = cmd.Length > 7 ? F(7) : 30f;
    cam.transform.position = aim - dir * dist; cam.transform.rotation = UnityEngine.Quaternion.LookRotation(dir, UnityEngine.Vector3.up);
    var rt = new UnityEngine.RenderTexture(W, H, 24); rt.antiAliasing = 8;
    cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
    UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = null;
    System.IO.File.WriteAllBytes("Temp/" + cmd[1] + ".png", tex.EncodeToPNG());
    rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
    cam.transform.position = oldPos; cam.transform.rotation = oldRot; cam.orthographic = oldOrtho; cam.fieldOfView = oldFov;
    return "rendered " + cmd[1] + " aim " + aim;
}
if (cmd[0] == "crates") {
    foreach (var id in cmd.Skip(1)) {
        var box = Protobot.Online.Cosmetics.Cases.First(c => c.id == id);
        var t = Protobot.Online.CaseArt.Picture(box);
        var rt = UnityEngine.RenderTexture.GetTemporary(t.width, t.height, 0); UnityEngine.Graphics.Blit(t, rt);
        UnityEngine.RenderTexture.active = rt; var copy = new UnityEngine.Texture2D(t.width, t.height, UnityEngine.TextureFormat.RGBA32, false); copy.ReadPixels(new UnityEngine.Rect(0, 0, t.width, t.height), 0, 0); copy.Apply(); UnityEngine.RenderTexture.active = null;
        UnityEngine.RenderTexture.ReleaseTemporary(rt);
        System.IO.File.WriteAllBytes("Temp/crate_" + id + ".png", copy.EncodeToPNG());
    }
    return "crates saved";
}
return "?";
