var rb = Protobot.Motion.Sandbox.Instance.Bodies().OrderByDescending(b => b.rb.mass).First().rb;
var r = "main body at " + rb.position.ToString("F2");
Protobot.Motion.Sandbox.TestSticks = null; Protobot.Motion.Sandbox.Stop();
return r;
