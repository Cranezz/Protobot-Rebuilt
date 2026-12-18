var s = UnityEngine.Shader.Find("Protobot/Finish");
var msgs = UnityEditor.ShaderUtil.GetShaderMessages(s);
var o = "supported " + s.isSupported + " msgs " + msgs.Length;
foreach (var m in msgs) o += " | " + m.severity + " " + m.line + " " + m.message;
return o;
