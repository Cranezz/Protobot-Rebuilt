var cam = Protobot.Interface.Overlay.ViewCamera;
return "cam " + cam.pixelWidth + "x" + cam.pixelHeight + " screen " + Screen.width + "x" + Screen.height + " center px " + cam.WorldToScreenPoint(new Vector3(2.64f, 11.25f, -3.69f)).ToString("F0");
