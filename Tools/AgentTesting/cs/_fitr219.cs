// random outlines: how many the least-area box refused though one angle fits (brute force each 0.05 deg), and any the new check gets wrong
var rng = new System.Random(4); int n = 0, saved = 0, wrong = 0; string first = ""; var lim = Protobot.Polycarb.SheetUsage.MaxPiece;
for (int k = 0; k < 3000; k++) { var pts = new System.Collections.Generic.List<Vector2>(); int c = 3 + rng.Next(4); for (int i = 0; i < c; i++) pts.Add(new Vector2((float)rng.NextDouble() * 8.4f, (float)rng.NextDouble() * 4.4f)); var h = Protobot.Polycarb.PolyPart.Hull(pts); if (h.Count < 3) continue; n++;
  var s = Protobot.Polycarb.PolyPart.SmallestBox(h).Item1; var old = Protobot.Polycarb.SheetUsage.Fits(s, lim); var f = Protobot.Polycarb.PolyPart.FittingBox(h, lim).Item1; var now = Protobot.Polycarb.SheetUsage.Fits(f, lim);
  bool brute = old; if (!old) for (int i = 0; i < 3600 && !brute; i++) brute = Protobot.Polycarb.SheetUsage.Fits(Protobot.Polycarb.PolyPart.BoxAt(h, i * 0.05f * Mathf.Deg2Rad), lim);
  if (now && !old) { saved++; if (first == "") first = s.ToString("F3") + " -> " + f.ToString("F3"); } if (now != brute) wrong++; }
return n + " outlines, wrongly refused before " + saved + " (first " + first + "), new check wrong " + wrong;
