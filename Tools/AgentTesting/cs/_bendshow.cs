var part = Protobot.PartsManager.GeneratePart("SHFT-High Strength-12", new Vector3(60f, 10f, 0f), Quaternion.identity);
var bends = new System.Collections.Generic.List<Protobot.Tools.PartBend.Bend>();
for (var n = 1; n <= 4; n++) bends.Add(new Protobot.Tools.PartBend.Bend { start = 2f * n, angle = 30f, toward = n * 45f, radius = 0.8f });
Protobot.Tools.PartBend.Show(part, bends, false);
var st = Protobot.PartsManager.GeneratePart("STDF-Standoff-6", new Vector3(60f, 12f, 3f), Quaternion.identity);
var sb2 = new System.Collections.Generic.List<Protobot.Tools.PartBend.Bend>();
if (st != null) { sb2.Add(new Protobot.Tools.PartBend.Bend { start = 1.5f, angle = 60f, toward = 0f, radius = 0.5f }); sb2.Add(new Protobot.Tools.PartBend.Bend { start = 3.5f, angle = -60f, toward = 0f, radius = 0.5f }); Protobot.Tools.PartBend.Show(st, sb2, false); }
return "ok " + part.GetComponent<Renderer>().bounds.center + " standoff " + (st != null);
