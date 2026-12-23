using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using HarmonyLib;

namespace PlanetFaster;

/// <summary>Hash of a method's code with names instead of tokens, so it only changes when the method itself does.</summary>
internal static class Fingerprint
{
    public static string Of(MethodBase m)
    {
        var sb = new StringBuilder();
        foreach (var ins in PatchProcessor.GetOriginalInstructions(m))
            sb.Append(ins.opcode.Name).Append(' ').Append(Operand(ins.operand)).Append('\n');
        ulong h = 14695981039346656037UL;
        foreach (char c in sb.ToString()) h = (h ^ c) * 1099511628211UL;
        return h.ToString("x16");
    }

    static string Name(Type t) => t == null ? "" : t.IsGenericType
        ? t.Namespace + "." + t.Name + "<" + string.Join(",", t.GetGenericArguments().Select(Name)) + ">" : t.Namespace + "." + t.Name;

    static string Operand(object o)
    {
        switch (o)
        {
            case null: return "";
            case Type t: return Name(t);
            case MethodBase m: return Name(m.DeclaringType) + "::" + m.Name + "(" + string.Join(",", m.GetParameters().Select(p => Name(p.ParameterType))) + ")";
            case FieldInfo f: return Name(f.DeclaringType) + "::" + f.Name;
            case LocalBuilder l: return "V" + l.LocalIndex;
            case Label l: return "L" + l.GetHashCode();
            case Label[] ls: return string.Join(",", ls.Select(l => "L" + l.GetHashCode()));
            case IFormattable n: return n.ToString(o is float || o is double ? "R" : null, System.Globalization.CultureInfo.InvariantCulture);
            default: return o.ToString();
        }
    }
}
