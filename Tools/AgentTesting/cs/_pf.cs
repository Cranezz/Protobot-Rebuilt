var m = Protobot.Interface.Theme.Bold.material;
var before = m.GetFloat("_PerspectiveFilter") + " sharp " + (m.HasProperty("_Sharpness") ? m.GetFloat("_Sharpness") : -9) + " scaleY " + m.GetFloat("_ScaleRatioA") + " grad " + m.GetFloat("_GradientScale") + " ws " + m.GetFloat("_WeightNormal");
m.SetFloat("_PerspectiveFilter", 0.875f);
return before;
