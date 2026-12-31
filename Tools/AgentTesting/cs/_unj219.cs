// (Play, simulating) the parts of every body no joint holds
var inst = typeof(Protobot.Motion.Sandbox).GetField("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
var bodyOf = (System.Collections.IDictionary)typeof(Protobot.Motion.Sandbox).GetField("bodyOf", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(inst);
var jointed = new System.Collections.Generic.HashSet<Rigidbody>(); foreach (var j in UnityEngine.Object.FindObjectsByType<Joint>(FindObjectsSortMode.None)) { jointed.Add(j.GetComponent<Rigidbody>()); jointed.Add(j.connectedBody); }
var sb = new System.Text.StringBuilder();
foreach (System.Collections.DictionaryEntry e in bodyOf) { var rb = (Rigidbody)e.Value.GetType().GetField("rb").GetValue(e.Value); var go = (GameObject)e.Key; if (rb == null || jointed.Contains(rb) || go == null) continue; sb.Append("m" + rb.mass.ToString("F3") + " " + go.GetComponent<Protobot.SavedObject>()?.id + " built at " + go.transform.position.ToString("F2") + " now " + rb.worldCenterOfMass.ToString("F2") + " neighbours " + string.Join(", ", Protobot.GroupManager.Neighbours(go).Select(g => g.GetComponent<Protobot.SavedObject>()?.id)) + "\n"); }
return sb.ToString();
