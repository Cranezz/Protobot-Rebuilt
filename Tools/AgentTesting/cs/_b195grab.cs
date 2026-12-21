// (Play, nothing selected) presses, drags and lets go of a move arrow whose part is gone: must not throw.
var n = 0; var bad = "";
foreach (var t in Resources.FindObjectsOfTypeAll<Protobot.Tools.ClickDragTool>()) {
    if (t.gameObject.scene.name == null || t.movementManager == null || t.refObj != null) continue;
    var e = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
    try { t.OnPointerDown(e); t.OnDrag(e); t.OnEndDrag(e); t.OnPointerUp(e); n++; } catch (System.Exception x) { bad += t.name + ": " + x.Message + "\n"; }
}
return n + " arrows and rings fine " + bad;
