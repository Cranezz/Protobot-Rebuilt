var g = Protobot.Game.SkillsGame.Current;
var m = g.GetType().GetMethod("Checks", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
var list = (System.Collections.IEnumerable)m.Invoke(g, null);
var sb = new System.Text.StringBuilder("preload " + g.preload + "\n");
foreach (var c in list) sb.AppendLine(c.ToString());
return sb.ToString();
