// (Play) builds the V5 Clawbot (Editor/ClawbotRig) on an empty build at the origin
var launch = GameObject.Find("Launch Canvas");
if (launch != null) foreach (var b in launch.GetComponentsInChildren<UnityEngine.UI.Button>(true)) if (b.name == "Close Button" && b.transform.parent.name == "Splash Screen" && b.gameObject.activeInHierarchy) b.onClick.Invoke();
Protobot.PartsManager.DestroyLoadedObjects();
return Protobot.EditorTools.ClawbotRig.Build();
