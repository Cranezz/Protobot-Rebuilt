var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None);
var sb = new System.Text.StringBuilder();
foreach (var id in new[] { "VXMOTIONPARTS-V5 Claw", "MOTR-11W", "CCHL-1x2-25", "BRAN", "BTRY", "UCHL-2x2-20" }) {
    var p = all.FirstOrDefault(s => s.id == id);
    if (p == null) continue;
    var pn = p.GetComponent<Parts_List.PartName>();
    sb.Append(id + ": " + (pn != null ? pn.weightInGrams.ToString("F0") + " g" : "no PartName") + "\n");
}
return sb.ToString();
