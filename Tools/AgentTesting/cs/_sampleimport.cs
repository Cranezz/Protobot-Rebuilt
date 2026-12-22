// The sample robots' pictures: how Unity imports them (see-through, any size, smooth when small). Editor, not Play.
UnityEditor.AssetDatabase.Refresh();
var n = 0;
foreach (var path in System.IO.Directory.GetFiles("Assets/ProtobotRebuilt/Resources/Samples/Pictures", "*.png")) {
    var p = path.Replace('\\', '/');
    var i = UnityEditor.AssetImporter.GetAtPath(p) as UnityEditor.TextureImporter;
    if (i == null) continue;
    i.textureType = UnityEditor.TextureImporterType.Default;
    i.npotScale = UnityEditor.TextureImporterNPOTScale.None;
    i.alphaIsTransparency = true;
    i.mipmapEnabled = true;
    i.wrapMode = TextureWrapMode.Clamp;
    i.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ;
    i.SaveAndReimport();
    n++;
}
return n + " pictures";
