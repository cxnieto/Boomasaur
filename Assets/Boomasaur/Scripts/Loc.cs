using System.Collections.Generic;
using UnityEngine;

/// English is written in the code; Resources/es.txt holds "english = spanish", one per line.
public static class Loc
{
    static Dictionary<string, string> es;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clean() => es = null;

    static Dictionary<string, string> Table
    {
        get
        {
            if (es != null) return es;
            es = new Dictionary<string, string>();
            var file = Resources.Load<TextAsset>("es");
            if (!file) return es;
            foreach (string line in file.text.Split('\n'))
            {
                int i = line.IndexOf(" = ");
                if (i > 0) es[line.Substring(0, i).Replace("\\n", "\n")] = line.Substring(i + 3).Trim('\r').Replace("\\n", "\n");
            }
            return es;
        }
    }

    public static string T(string s)
    {
        if (string.IsNullOrEmpty(s) || !Options.Spanish) return s;
        if (Table.TryGetValue(s, out string t)) return t;
        return s;
    }

    public static string F(string s, params object[] a)
    {
        for (int i = 0; i < a.Length; i++) if (a[i] is string w) a[i] = T(w);
        return string.Format(T(s), a);
    }

    /// The rules speak English ("Windfall! +1.2M"): translate the sentence and keep the number.
    public static string News(string s)
    {
        int i = s.IndexOf('+');
        if (i < 0) return T(s);
        int e = s.IndexOf(' ', i);
        if (e < 0) e = s.Length;
        return string.Format(T(s.Substring(0, i) + "+{0}" + s.Substring(e)), s.Substring(i + 1, e - i - 1));
    }

    public static string Rules(string s)
    {
        var parts = s.Split(new[] { ". " }, System.StringSplitOptions.None);
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i].EndsWith(".") ? parts[i] : parts[i] + ".";
            var n = System.Text.RegularExpressions.Regex.Match(p, "[0-9]+");
            parts[i] = n.Success ? string.Format(T(p.Replace(n.Value, "{0}")), n.Value) : T(p);
        }
        return string.Join(" ", parts);
    }

    static readonly string[] big = { "thousand", "mil", "million", "millones", "billion", "mil millones", "trillion", "billones", "quadrillion", "mil billones", "quintillion", "trillones", "sextillion", "mil trillones", "septillion", "cuatrillones", "octillion", "mil cuatrillones", "nonillion", "quintillones", "decillion", "mil quintillones" };

    public static string Words(string n)
    {
        int i = n.IndexOf(' ');
        if (i < 0 || !Options.Spanish) return n;
        for (int k = 0; k < big.Length; k += 2) if (string.CompareOrdinal(n, i + 1, big[k], 0, 99) == 0) return n.Substring(0, i + 1) + big[k + 1];
        return n;
    }
}
