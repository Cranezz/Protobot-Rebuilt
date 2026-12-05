PlayerPrefs.SetString("V2.Birth", "2000-03"); PlayerPrefs.SetInt("V2.TermsAgreed", Protobot.Online.AgeCheck.TermsVersion);
var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
var o = new Protobot.Online.MatchSessions.HostOptions { name = "Agent voice test", mode = 0, maxPlayers = 4 };
var t = Protobot.Online.MatchSessions.Host(o);
t.ContinueWith(r => System.IO.File.WriteAllText("Temp/mp_code.txt", (Protobot.Online.MatchSessions.Current != null ? Protobot.Online.MatchSessions.Current.Code : "none")));
return "hosting";
