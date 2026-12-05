var b = UnityEngine.Object.FindFirstObjectByType<Protobot.Builds.BuildsManager>(FindObjectsInactive.Include);
b.buildPath = @"C:\Users\kille\AppData\Local\Temp\claude\5b0c4ec0a185a9e3\8d21650f-8a3d-4b32-911f-851c0b975844\scratchpad\forum\V5 Clawbot.pbb";
b.MarkSaved();
return "named " + b.GetFileName();
