var r = "mine=" + Protobot.Online.Badges.Text + " cached=" + PlayerPrefs.GetString(Protobot.Online.Badges.CachedKey, "") + " guest=" + Protobot.Online.Accounts.IsGuest + "\nrecent=" + PlayerPrefs.GetString("recentBuilds", "");
return r;
