// (Play) Balance (Motion/Balance) of the open build: "on"/"off" (the advanced view), else the numbers.
var cmd = System.IO.File.Exists("Temp/balance.txt") ? System.IO.File.ReadAllText("Temp/balance.txt").Trim() : "";
if (cmd == "on") Protobot.Interface.AdvancedView.On = true;
if (cmd == "off") Protobot.Interface.AdvancedView.On = false;
var s = Protobot.Motion.Balance.Measure();
if (s == null) return "nothing";
var inv = System.Globalization.CultureInfo.InvariantCulture;
return "cog " + s.center.ToString("F2") + " height " + (s.center.y - s.floor).ToString("F2", inv) + " lb " + (s.grams / 453.592f).ToString("F2", inv)
    + " support " + s.support.Count + " pts, tipping " + s.tipping + " speedUp " + s.speedUp.ToString("F2", inv) + " brake " + s.brake.ToString("F2", inv) + " turn " + s.turn.ToString("F2", inv)
    + " fwd " + s.forward.ToString("F2");
