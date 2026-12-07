var btn = GameObject.Find("Build Canvas").transform.Find("Camera Options/Orbit Button");
var b = btn.GetComponent<UnityEngine.UI.Button>();
var s = "onClick " + b.onClick.GetPersistentEventCount();
for (var i = 0; i < b.onClick.GetPersistentEventCount(); i++) s += " " + b.onClick.GetPersistentTarget(i) + "." + b.onClick.GetPersistentMethodName(i);
var et = btn.GetComponent<UnityEngine.EventSystems.EventTrigger>();
foreach (var e in et.triggers) { s += "\n" + e.eventID + ":"; for (var i = 0; i < e.callback.GetPersistentEventCount(); i++) s += " " + e.callback.GetPersistentTarget(i) + "." + e.callback.GetPersistentMethodName(i); }
var sphere = GameObject.Find("Orbit UI").transform.Find("Sphere").GetComponent<MeshRenderer>().sharedMaterial;
s += "\nsphere shader " + sphere.shader.name + " supported " + sphere.shader.isSupported;
return s;
