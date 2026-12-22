// (Play) Presses Open (or Drive) on the sample named in Temp/sopen.txt ("Open|NAME") in the Sample robots window.
var c = System.IO.File.ReadAllText("Temp/sopen.txt").Trim().Split('|');
var card = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).FirstOrDefault(r => r.name == c[1] && r.Find("Buttons") != null);
if (card == null) return "no card";
card.Find("Buttons/" + c[0]).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
return "pressed " + c[0] + " " + c[1];
