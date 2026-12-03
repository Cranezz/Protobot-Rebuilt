// (Play) Voice chat (build 132). Temp/voice.txt: "state" (mode, connected, mic, level, channels and their participants
// with energy/speech, input devices), "open" (open mic), "ptt", "off", "toggle", "shot NAME" (screenshot).
var cmd = System.IO.File.ReadAllText("Temp/voice.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
if (cmd[0] == "open") Protobot.Online.Voice.Current = Protobot.Online.Voice.Mode.OpenMic;
if (cmd[0] == "ptt") Protobot.Online.Voice.Current = Protobot.Online.Voice.Mode.PushToTalk;
if (cmd[0] == "off") Protobot.Online.Voice.Current = Protobot.Online.Voice.Mode.Off;
if (cmd[0] == "toggle") Protobot.Online.Voice.Toggle();
if (cmd[0] == "level") { typeof(Protobot.Online.Voice).GetField("TestLevel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, float.Parse(cmd[1], System.Globalization.CultureInfo.InvariantCulture)); return "test level " + cmd[1]; }
if (cmd[0] == "shot") { Protobot.Editor.Playtest.Screenshot(cmd[1]); return "shot"; }
sb.AppendLine("mode " + Protobot.Online.Voice.Current + " active " + Protobot.Online.Voice.Active + " connected " + Protobot.Online.Voice.Connected + " mic " + Protobot.Online.Voice.MicOpen + " level " + Protobot.Online.Voice.Level.ToString("F2") + " problem " + Protobot.Online.Voice.Problem);
try {
  var v = Unity.Services.Vivox.VivoxService.Instance;
  sb.AppendLine("logged in " + v.IsLoggedIn + " input muted " + v.IsInputDeviceMuted + " input " + (v.ActiveInputDevice != null ? v.ActiveInputDevice.DeviceName : "none") + " of " + v.AvailableInputDevices.Count);
  foreach (var kv in v.ActiveChannels) {
    sb.AppendLine("channel " + kv.Key + ": " + kv.Value.Count + " in it");
    foreach (var p in kv.Value) sb.AppendLine("  " + p.DisplayName + (p.IsSelf ? " (me)" : "") + " energy " + p.AudioEnergy.ToString("F2") + " speech " + p.SpeechDetected + " muted " + p.IsMuted);
  }
} catch (System.Exception e) { sb.AppendLine("vivox: " + e.Message); }
return sb.ToString();
