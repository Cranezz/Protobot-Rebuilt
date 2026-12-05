// Temp/geariter.txt "POS VEL": the gear joints' bodies' solver iterations for the next simulation
var p = System.IO.File.ReadAllText("Temp/geariter.txt").Trim().Split(' ');
var t = typeof(Protobot.Motion.Sandbox); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
t.GetField("GearIterations", F).SetValue(null, int.Parse(p[0])); t.GetField("GearVelocityIterations", F).SetValue(null, int.Parse(p[1]));
return "gear iterations " + p[0] + "/" + p[1];
