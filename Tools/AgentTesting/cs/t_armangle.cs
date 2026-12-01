var arm = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16 && Mathf.Abs(r.mass - 0.077f) < 0.002f).FirstOrDefault();
if (arm == null) return "no arm";
var f = arm.rotation * Vector3.forward; var u = arm.rotation * Vector3.up;
return "arm fwd " + f.ToString("F3") + " up " + u.ToString("F3") + " w " + (arm.angularVelocity * Mathf.Rad2Deg).ToString("F1");
