// (Play) Opens the home menu again (the hidden "Splash Screen Button", as Back to menu does).
var b = System.Linq.Enumerable.FirstOrDefault(Resources.FindObjectsOfTypeAll<UnityEngine.UI.Button>(), x => x.name == "Splash Screen Button" && x.gameObject.scene.IsValid());
if (b == null) return "no button";
b.onClick.Invoke();
return "home";
