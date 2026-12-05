var sb = new System.Text.StringBuilder();
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16).OrderByDescending(r => r.mass).Take(4)) {
    var first = rb.GetComponentsInChildren<Renderer>().Select(r => r.name.Replace("(Clone)", "")).FirstOrDefault();
    sb.Append(first + " m " + rb.mass.ToString("F2") + " w " + (rb.angularVelocity * Mathf.Rad2Deg).ToString("F0") + " deg/s v " + rb.linearVelocity.ToString("F1") + " up " + rb.transform.up.ToString("F2") + "\n");
}
return sb.ToString();
