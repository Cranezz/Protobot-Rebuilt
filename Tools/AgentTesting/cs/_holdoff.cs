var h = UnityEngine.Object.FindObjectsByType<Protobot.Motion.BatteryHold>(FindObjectsSortMode.None).First();
h.enabled = false;
var b = h.gameObject; b.transform.position += Vector3.up * 30f;
return "battery hold off, battery moved up 30";
