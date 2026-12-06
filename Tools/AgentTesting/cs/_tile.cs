// Clicks the parts list's visible tile labelled Temp/tile.txt (the whole tile's Button, or a pointer click).
var want = System.IO.File.ReadAllText("Temp/tile.txt").Trim();
var pb = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.PartsBrowser>();
foreach (var t in pb.GetComponentsInChildren<TMPro.TMP_Text>()) {
    if (t.text != want) continue;
    var b = t.GetComponentInParent<UnityEngine.UI.Button>();
    if (b != null) { b.onClick.Invoke(); return "clicked button " + b.name; }
    var go = t.transform.parent.gameObject;
    UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(go, new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left }, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
    return "pointer click on " + go.name;
}
return "no tile " + want;
