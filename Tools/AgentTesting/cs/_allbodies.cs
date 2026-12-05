var sb = new System.Text.StringBuilder();
foreach (var rb in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16).OrderByDescending(r => r.mass)) {
    var names = rb.GetComponentsInChildren<Renderer>().Select(r => r.name.Replace("(Clone)", "").Replace(" (Instance)", "")).GroupBy(n => n).Select(g => g.Key + (g.Count() > 1 ? "x" + g.Count() : ""));
    sb.Append("m " + rb.mass.ToString("F2") + " cols " + rb.GetComponentsInChildren<Collider>().Length + ": " + string.Join(", ", names) + "\n");
}
return sb.ToString();
