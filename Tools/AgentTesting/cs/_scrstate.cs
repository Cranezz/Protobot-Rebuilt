var s = UnityEngine.Object.FindAnyObjectByType<Protobot.Online.OnlineScreen>(UnityEngine.FindObjectsInactive.Include);
if (s == null) return "no screen";
var canv = s.GetComponentInParent<Canvas>(true);
return "active " + s.isActiveAndEnabled + " go " + s.gameObject.activeInHierarchy + " canvas " + (canv != null ? canv.name + " " + canv.enabled + " sort " + canv.sortingOrder : "none") + " children " + s.transform.childCount;
