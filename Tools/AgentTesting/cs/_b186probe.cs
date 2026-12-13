// (Play) sets DemoPlayer.Probe to what the Move tool's face picking sees (for "probe" lines in a demo).
Protobot.Builds.DemoPlayer.Probe = () => {
    var mgr = UnityEngine.Object.FindAnyObjectByType<Protobot.Tools.MoveFaces>(FindObjectsInactive.Include);
    var f = typeof(Protobot.Tools.MoveFaces).GetField("hovered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    var h = mgr != null ? f.GetValue(mgr) as Protobot.Interface.FacePatch : null;
    var ov = Protobot.Interface.Overlay.Instance;
    var quads = ov == null ? -1 : ((System.Collections.ICollection)typeof(Protobot.Interface.Overlay).GetField("quads", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(ov)).Count;
    var hit = Protobot.Interface.FeaturePicker.PartUnderMouse(out var rh);
    return "frame " + Time.frameCount + " mgr " + (mgr != null) + " active " + (mgr != null && mgr.isActiveAndEnabled) + " hovered " + (h != null ? h.Triangles.ToString() : "null") + " quads " + quads
        + " mouse " + Protobot.MouseInput.Position + " overUI " + Protobot.MouseInput.overUI + " under " + (hit != null ? hit.name + "/" + rh.collider.name : "-") + " tool " + Protobot.Interface.ToolRail.Current
        + " flush " + (Protobot.Tools.FlushTool.Instance != null);
};
return "probe set";
