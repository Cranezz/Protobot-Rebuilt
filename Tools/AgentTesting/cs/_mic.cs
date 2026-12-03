// "start": records the default mic into a looping 2 s clip; "read": the loudest and RMS level of the last 0.5 s.
var cmd = System.IO.File.ReadAllText("Temp/mic.txt").Trim();
var go = GameObject.Find("MicProbe");
if (cmd == "start") {
  if (go == null) { go = new GameObject("MicProbe"); go.AddComponent<AudioSource>(); }
  var src = go.GetComponent<AudioSource>();
  src.clip = Microphone.Start(null, true, 2, 16000);
  return "devices: " + string.Join(" | ", Microphone.devices) + "; recording " + Microphone.IsRecording(null);
}
var clip = go.GetComponent<AudioSource>().clip;
var pos = Microphone.GetPosition(null);
var n = 8000; var data = new float[n];
var start = pos - n; if (start < 0) start += clip.samples;
clip.GetData(data, start);
float peak = 0, sum = 0; foreach (var x in data) { peak = Mathf.Max(peak, Mathf.Abs(x)); sum += x * x; }
if (cmd == "stop") { Microphone.End(null); UnityEngine.Object.Destroy(go); }
return "pos " + pos + " peak " + peak.ToString("F4") + " rms " + Mathf.Sqrt(sum / n).ToString("F5");
