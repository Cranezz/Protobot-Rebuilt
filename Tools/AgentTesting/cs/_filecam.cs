var data = Protobot.Builds.BuildFile.Read(@"C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Sample Builds/Override Demo Robot.pbb");
var f = data.GetType().GetFields().Where(x => x.Name.ToLower().Contains("cam")).Select(x => x.Name + "=" + Newtonsoft.Json.JsonConvert.SerializeObject(x.GetValue(data)));
var pc = Protobot.PivotCamera.Main;
return string.Join("\n", f) + "\npivot " + (pc == null ? "null" : pc.transform.position + " " + pc.GetType().GetFields(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic).Where(x=>x.FieldType==typeof(float)||x.FieldType==typeof(Vector3)).Select(x=>x.Name+"="+x.GetValue(pc)).Aggregate("",(a,b)=>a+" "+b));
