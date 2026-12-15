// Temp/b189flags.txt: three 0/1 = CascadeRopesOff LooseHoleOff ChainTieCapOff
var v = System.IO.File.ReadAllText("Temp/b189flags.txt").Trim().Split(' ');
var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var names = new[] { "CascadeRopesOff", "LooseHoleOff", "ChainTieCapOff" };
var sb = new System.Text.StringBuilder();
for (var i = 0; i < names.Length; i++) { var on = v.Length > i && v[i] == "1"; typeof(Protobot.Motion.Sandbox).GetField(names[i], BF).SetValue(null, on); sb.Append(names[i] + "=" + on + " "); }
return sb.ToString();
