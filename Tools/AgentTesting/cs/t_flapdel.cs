var n = 0;
foreach (var t in Protobot.Motion.ZipTie.All.ToList()) { UnityEngine.Object.Destroy(t.gameObject); n++; }
return "deleted " + n;
