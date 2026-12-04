using System;
using System.Reflection;

namespace ProtobotCadBridge {
    /// <summary>Late-bound calls on a CAD program's automation objects. SolidWorks' objects don't give C#'s `dynamic`
    /// their type information when called from another program, so methods and properties are invoked by name.</summary>
    public static class Com {
        public static object Call(object o, string name, params object[] args) =>
            o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args);

        public static object Get(object o, string name, params object[] args) =>
            o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, args);

        public static void Set(object o, string name, object value) =>
            o.GetType().InvokeMember(name, BindingFlags.SetProperty, null, o, new[] { value });

        /// <summary>A call with by-reference (out) arguments: their new values are written back into `args`.</summary>
        public static object CallRef(object o, string name, object[] args, params int[] byRef) {
            var mods = new ParameterModifier(args.Length);
            foreach (var i in byRef) mods[i] = true;
            return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args, new[] { mods }, null, null);
        }

        public static string Str(object o, string name, params object[] args) => Get(o, name, args) as string ?? "";
        public static bool Bool(object o, string name) { try { return Convert.ToBoolean(Call(o, name)); } catch { return Convert.ToBoolean(Get(o, name)); } }
        public static int Int(object o, string name) => Convert.ToInt32(Get(o, name));
    }
}
