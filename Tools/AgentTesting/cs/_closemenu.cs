var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
return "closed " + (close != null) + " mask " + Camera.main.cullingMask;
