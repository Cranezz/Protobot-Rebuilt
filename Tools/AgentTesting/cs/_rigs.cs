var sb = new System.Text.StringBuilder("loadout " + Protobot.Online.Cosmetics.Loadout + " running " + Protobot.Motion.Sandbox.Running + " rigs " + Protobot.Online.CosmeticRig.Rigs.Count);
foreach (var kv in Protobot.Online.CosmeticRig.Rigs) { var r = kv.Value; if (r == null) { sb.Append(" null"); continue; } sb.Append(" | " + r.Measured + " | " + kv.Key + " at " + r.transform.position.ToString("F1") + " children " + r.transform.childCount); foreach (UnityEngine.Transform c in r.transform) sb.Append(" " + c.name + "@" + c.position.ToString("F1")); }
return sb.ToString();
