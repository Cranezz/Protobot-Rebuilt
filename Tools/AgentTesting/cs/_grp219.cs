// (Play, building) every part whose bounds touch y > Temp/grp219.txt: id, place, size, neighbours count, by group of connected parts
float lo = float.Parse(System.IO.File.ReadAllText("Temp/grp219.txt").Trim()); var sb = new System.Text.StringBuilder();
var all = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.id != null).ToList(); var seen = new System.Collections.Generic.HashSet<GameObject>(); int g = 0;
foreach (var s in all) { if (seen.Contains(s.gameObject)) continue; var q = new System.Collections.Generic.Queue<GameObject>(); q.Enqueue(s.gameObject); seen.Add(s.gameObject); var list = new System.Collections.Generic.List<GameObject>();
  while (q.Count > 0) { var p = q.Dequeue(); list.Add(p); foreach (var n in Protobot.GroupManager.Neighbours(p)) if (n != null && seen.Add(n)) q.Enqueue(n); }
  if (!list.Any(p => p.GetComponentInChildren<Renderer>() != null && p.GetComponentInChildren<Renderer>().bounds.max.y > lo)) continue; g++; sb.Append("group " + g + " (" + list.Count + ")\n");
  foreach (var p in list) { var b = p.GetComponentInChildren<Renderer>().bounds; if (b.max.y > lo) sb.Append("   " + p.GetComponent<Protobot.SavedObject>().id + " at " + b.center.ToString("F2") + " size " + b.size.ToString("F2") + " fwd " + p.transform.forward.ToString("F1") + "\n"); } }
return sb.ToString();
