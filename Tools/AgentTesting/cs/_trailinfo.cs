var t = UnityEngine.Object.FindAnyObjectByType<UnityEngine.TrailRenderer>();
if (t == null) return "no trail";
var p = t.positionCount > 0 ? t.GetPosition(t.positionCount - 1) : UnityEngine.Vector3.zero;
return "id " + t.GetInstanceID() + " rig " + t.transform.parent.GetInstanceID() + " points " + t.positionCount + " time " + t.time + " minDist " + t.minVertexDistance + " at " + t.transform.position + " last " + p + " timeScale " + UnityEngine.Time.timeScale + " frame " + UnityEngine.Time.frameCount + " paused " + UnityEditor.EditorApplication.isPaused;
