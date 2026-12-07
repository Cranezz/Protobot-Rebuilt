// (Play) Temp/stick.txt "LX LY RX RY" or "off"
var t = System.IO.File.ReadAllText("Temp/stick.txt").Trim().Split(' ');
if (t[0] == "off") { Protobot.Motion.Sandbox.TestSticks = null; return "off"; }
var inv = System.Globalization.CultureInfo.InvariantCulture;
var a = new Vector2(float.Parse(t[0], inv), float.Parse(t[1], inv)); var b = new Vector2(float.Parse(t[2], inv), float.Parse(t[3], inv));
Protobot.Motion.Sandbox.TestSticks = () => (a, b);
return "sticks " + a + " " + b;
