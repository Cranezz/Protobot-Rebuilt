// (Play) Build 183 checks. Temp/b183.txt: "unsaved" / "unsavedoff" / "doc notes|terms|privacy|credits" / "scroll N" / "close".
var cmd = System.IO.File.ReadAllText("Temp/b183.txt").Trim();
var parts = cmd.Split(' ');
if (cmd == "unsaved" || cmd == "unsavedoff") {
    var ui = UnityEngine.Object.FindObjectsByType<Protobot.UI.UnsavedChangesUI>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
    if (ui.Length == 0) return "no unsaved window";
    if (cmd == "unsaved") ui[0].Enable(false); else ui[0].gameObject.SetActive(false);
    return "unsaved " + ui[0].gameObject.activeInHierarchy;
}
if (parts[0] == "doc") {
    if (parts[1] == "notes") Protobot.Interface.PatchNotes.Open();
    else Protobot.Interface.LegalDocs.Open(parts[1] == "terms" ? Protobot.Interface.LegalDocs.Doc.Terms : parts[1] == "privacy" ? Protobot.Interface.LegalDocs.Doc.Privacy : Protobot.Interface.LegalDocs.Doc.Credits);
    return "opened " + parts[1];
}
if (parts[0] == "scroll") {
    var rects = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.ScrollRect>(UnityEngine.FindObjectsSortMode.None);
    var sr = System.Linq.Enumerable.FirstOrDefault(rects, r => r.content != null && r.content.GetComponentInChildren<TMPro.TMP_Text>() != null && r.GetComponentInParent<Canvas>() != null && r.name == "Text" || r.name == "Notes");
    if (sr == null) return "no scroll rect (" + rects.Length + ")";
    var before = sr.verticalNormalizedPosition;
    var ev = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { scrollDelta = new UnityEngine.Vector2(0, -float.Parse(parts[1])) };
    var cam = sr.GetComponentInParent<Canvas>().worldCamera;
    var screen = UnityEngine.RectTransformUtility.WorldToScreenPoint(cam, sr.viewport.TransformPoint(sr.viewport.rect.center));
    ev.position = screen;
    var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
    UnityEngine.EventSystems.EventSystem.current.RaycastAll(ev, hits);
    var top = hits.Count > 0 ? hits[0].gameObject : null;
    var handler = top != null ? UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IScrollHandler>(top) : null;
    if (handler != null) UnityEngine.EventSystems.ExecuteEvents.Execute(handler, ev, UnityEngine.EventSystems.ExecuteEvents.scrollHandler);
    var text = sr.content.GetComponentInChildren<TMPro.TMP_Text>();
    return "content " + sr.content.rect.height.ToString("0") + " view " + sr.viewport.rect.height.ToString("0") + " text pref " + text.preferredHeight.ToString("0") + " chars " + text.text.Length
        + " pos " + before.ToString("0.000") + " -> " + sr.verticalNormalizedPosition.ToString("0.000") + " top hit " + (top != null ? top.name + "/" + (top.transform.parent ? top.transform.parent.name : "") : "none") + " handler " + (handler != null ? handler.name : "none");
}
if (cmd == "close") { Protobot.Interface.Dialog.CloseAll(); return "closed"; }
return "?";
