var t = typeof(Protobot.RobotCode.CodePanel);
var panel = UnityEngine.Object.FindFirstObjectByType<Protobot.RobotCode.CodePanel>();
t.GetMethod("UseExample", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(panel, new object[] { 14 });
return "example set";
