var sb = new System.Text.StringBuilder();
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16).OrderByDescending(r => r.linearVelocity.magnitude).Take(8)) {
    var src = string.Join(",", rb.GetComponentsInChildren<Renderer>().Take(4).Select(r => r.name.Replace("(Clone)", "")));
    sb.Append(rb.name + " m " + rb.mass.ToString("F2") + " v " + rb.linearVelocity.magnitude.ToString("F0") + " w " + rb.angularVelocity.magnitude.ToString("F0") + " at " + rb.position.ToString("F1") + " kin " + rb.isKinematic + " [" + src + "]\n");
}
return sb.ToString();
