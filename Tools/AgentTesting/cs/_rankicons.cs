// A sheet of every rank icon (Ranked.Icon) rendered offscreen to Temp/rankicons.png: columns = tiers, rows = divisions 3..1, plus Champion and Unranked.
var W = 1500; var H = 620;
var root = new UnityEngine.GameObject("RankSheet"); root.layer = 5;
var cam = new UnityEngine.GameObject("RankCam").AddComponent<UnityEngine.Camera>();
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.10f, 0.11f, 0.14f, 1f);
cam.cullingMask = 1 << 5; cam.orthographic = true; cam.enabled = false;
var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt;
var canvas = root.AddComponent<UnityEngine.Canvas>(); canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 5;
var crt = root.GetComponent<UnityEngine.RectTransform>();
System.Action<int, float, float, string> Put = (idx, x, y, label) => {
    var cell = new UnityEngine.GameObject("Cell", typeof(UnityEngine.RectTransform)); cell.layer = 5;
    var rtc = (UnityEngine.RectTransform)cell.transform; rtc.SetParent(root.transform, false);
    rtc.anchorMin = rtc.anchorMax = new UnityEngine.Vector2(0, 1); rtc.sizeDelta = new UnityEngine.Vector2(96, 96); rtc.anchoredPosition = new UnityEngine.Vector2(x, -y);
    var g = Protobot.Online.Ranked.Icon(rtc, idx, 96f); g.gameObject.layer = 5;
    var t = new UnityEngine.GameObject("Label", typeof(UnityEngine.RectTransform)); t.layer = 5;
    var tr = (UnityEngine.RectTransform)t.transform; tr.SetParent(root.transform, false);
    tr.anchorMin = tr.anchorMax = new UnityEngine.Vector2(0, 1); tr.sizeDelta = new UnityEngine.Vector2(150, 30); tr.anchoredPosition = new UnityEngine.Vector2(x, -y - 66);
    var tm = t.AddComponent<TMPro.TextMeshProUGUI>(); tm.text = label; tm.fontSize = 18; tm.alignment = TMPro.TextAlignmentOptions.Center; tm.color = UnityEngine.Color.white;
    if (Protobot.Interface.Theme.Bold != null) tm.font = Protobot.Interface.Theme.Bold;
};
for (int tier = 0; tier < 8; tier++) for (int d = 1; d <= 3; d++) {
    int idx = tier * 3 + d - 1;
    Put(idx, 90 + tier * 160, 90 + (3 - d) * 170, Protobot.Online.Ranked.Name(idx));
}
Put(24, 90 + 8 * 160, 90 + 170, "Champion");
Put(-1, 90 + 8 * 160, 90 + 340, "Unranked");
UnityEngine.Canvas.ForceUpdateCanvases();
cam.Render();
var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
UnityEngine.RenderTexture.active = prev;
System.IO.File.WriteAllBytes("Temp/rankicons.png", tex.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(cam.gameObject); rt.Release();
return "saved, font " + (Protobot.Interface.Theme.Bold != null);
