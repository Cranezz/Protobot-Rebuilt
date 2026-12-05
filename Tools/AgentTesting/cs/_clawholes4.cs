var type = Protobot.PartsManager.GetPartType("VXMOTIONPARTS");
var d = type.GetComponentsInChildren<Protobot.PartData>(true).First(x => x.name.Contains("Claw"));
var sb = new System.Text.StringBuilder();
foreach (var h in d.GetComponentsInChildren<Protobot.HoleCollider>(true)) {
    var p = h.transform.localPosition; var f = h.transform.localRotation * Vector3.forward;
    sb.Append("hole " + p.ToString("F3") + " f " + f.ToString("F2") + " s " + h.transform.localScale.ToString("F3") + " " + h.holeType + System.Environment.NewLine);
}
foreach (var t in Protobot.PartsManager.partTypes) {
    var id = t.id;
    if (id == "SCRW" || id == "SPCR" || id == "RSSP" || id == "NUT" || id == "VXSPACERS" || id == "WASH") {
        var g = t.GetComponent<Protobot.PartGenerator>();
        sb.Append(id + ": p1 " + string.Join(",", g.GetParam1Options()) + " | p2 " + (g.UsesTwoParams ? string.Join(",", g.GetParam2Options()) : "") + System.Environment.NewLine);
    }
}
return sb.ToString();
