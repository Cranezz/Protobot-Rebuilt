// (Play, simulating) the heaviest robot body's place, the fastest body, the stage slides' places (0 = middle of travel).
Rigidbody main = null; float fast = 0f;
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) {
    if (rb.gameObject.layer != 16 || rb.isKinematic) continue;
    if (main == null || rb.mass > main.mass) main = rb;
    fast = Mathf.Max(fast, rb.linearVelocity.magnitude);
}
var sb = new System.Text.StringBuilder("main " + (main ? main.worldCenterOfMass.ToString("F2") : "-") + " fastest " + fast.ToString("0.0") + " | stage y");
var stages = new System.Collections.Generic.List<Rigidbody>();
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (rb.gameObject.layer == 16 && !rb.isKinematic && rb.mass > 0.035f && rb.mass < 0.2f) stages.Add(rb);
stages.Sort((x, y) => y.mass.CompareTo(x.mass));
foreach (var rb in stages) sb.Append(" " + rb.mass.ToString("F3") + ":" + rb.worldCenterOfMass.y.ToString("F2"));
sb.Append(" | slides");
foreach (var j in UnityEngine.Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None)) {
    if (j.xMotion != ConfigurableJointMotion.Limited || j.yMotion != ConfigurableJointMotion.Locked || j.angularXMotion != ConfigurableJointMotion.Locked || j.enablePreprocessing || j.connectedBody == null) continue;
    var a = j.GetComponent<Rigidbody>(); var b = j.connectedBody;
    var axis = a.transform.TransformDirection(j.axis).normalized;
    var t = Vector3.Dot(a.transform.TransformPoint(j.anchor) - b.transform.TransformPoint(j.connectedAnchor), axis) * Mathf.Sign(-axis.y);
    sb.Append(" " + t.ToString("0.00") + "/" + j.linearLimit.limit.ToString("0.00"));
}
return sb.ToString();
