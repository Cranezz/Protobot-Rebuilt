var st = Protobot.Motion.Balance.Measure();
var s = "cog " + st.center.ToString("F2") + " grams " + st.grams.ToString("F0") + " speedUp " + st.speedUp.ToString("F2") + " brake " + st.brake.ToString("F2") + " turn " + st.turn.ToString("F2");
foreach (var id in new[] { "VXMOTIONPARTS-V5 Claw", "MOTR-11W", "BTRY", "BRAN", "VXWHEELS-4\" Omni Wheel", "VXWHEELS-4\" Traction Wheel", "CCHL-1x2-25" })
    s += " | " + id + " " + string.Join(",", UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id == id).Select(o => o.GetComponent<Parts_List.PartName>().weightInGrams.ToString("F0")));
return s;
