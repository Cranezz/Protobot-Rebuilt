// Lists each renderer of the Brain and the omni wheels: materials (shader, color, texture) and anything set per
// renderer through a MaterialPropertyBlock (what a stand-in copy wouldn't carry).
var sb = new System.Text.StringBuilder();
var block = new UnityEngine.MaterialPropertyBlock();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) {
    if (!(s.id.StartsWith("BRAN") || s.id.StartsWith("OMNI"))) continue;
    sb.Append("== ").Append(s.id).Append(" ").Append(s.name).Append(" at ").Append(s.transform.position).Append('\n');
    foreach (var r in s.GetComponentsInChildren<UnityEngine.Renderer>(true)) {
        sb.Append("  ").Append(r.name).Append(r.enabled ? "" : " (off)").Append(" ").Append(r.GetType().Name);
        if (r.HasPropertyBlock()) {
            r.GetPropertyBlock(block);
            sb.Append(" BLOCK base=").Append(block.GetColor("_BaseColor")).Append(" map=").Append(block.GetTexture("_BaseMap") != null ? block.GetTexture("_BaseMap").name : "-");
        }
        sb.Append('\n');
        foreach (var m in r.sharedMaterials) {
            if (m == null) { sb.Append("    null\n"); continue; }
            sb.Append("    ").Append(m.name).Append(" | ").Append(m.shader.name);
            if (m.HasProperty("_BaseColor")) sb.Append(" base=").Append(m.GetColor("_BaseColor"));
            if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) sb.Append(" map=").Append(m.GetTexture("_BaseMap").name);
            if (m.IsKeywordEnabled("_EMISSION")) sb.Append(" EMISSION ").Append(m.GetColor("_EmissionColor"));
            sb.Append('\n');
        }
    }
}
return sb.ToString();
