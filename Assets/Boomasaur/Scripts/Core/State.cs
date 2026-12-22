using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Boom.Core
{
    public sealed class Order
    {
        public int guest, recipe = -1, line, berries;
        public double need, pay, left, patience;
    }

    public sealed class Buff
    {
        public string name;
        public double valley = 1, touch = 1, left, total;
    }

    public sealed class Run
    {
        public double eggs, laid, seconds;
        public int click, auto, value;
        public int[] own = new int[Content.Species.Length];
        public bool[] upgrades = new bool[Content.Upgrades.Length];
    }

    public sealed class Profile
    {
        public double laid, berries, fossils, fossilTotal, bestRate, seconds, berryTotal;
        public int era, impacts, strata;
        public int[] helpers = new int[Content.Helpers.Length];
        public int[] posts = Fill(Content.Helpers.Length, -1);
        public int[] recipes = Start(Content.Recipes.Length);
        public List<int> menu = new List<int> { 0 };
        public bool[] knots = new bool[Content.Knots.Length];
        public bool[] feats = new bool[Content.Feats.Length];
        public bool[] stickers = new bool[Content.Stickers.Length];
        public int[] trials = new int[Content.Trials.Length];
        public bool[] story = new bool[Content.Story.Length];
        public bool[] guests = new bool[Content.Guests.Length];
        public int[] bones = new int[Content.Species.Length];
        public bool[] seen = new bool[11];
        public double[] stats = new double[Enum.GetValues(typeof(Stat)).Length];
        public int dailyDone, dailyBest, tutorial;
        public long saved;
        public uint seed = 12345;

        static int[] Fill(int n, int v) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = v; return a; }
        static int[] Start(int n) { var a = new int[n]; a[0] = 1; return a; }
    }

    public static class Codec
    {
        const string Head = "boomasaur 1";
        static readonly CultureInfo inv = CultureInfo.InvariantCulture;

        public static string Write(Profile p, Run r)
        {
            var b = new StringBuilder(Head).Append('\n');
            void N(string k, double v) => b.Append(k).Append(' ').Append(v.ToString("R", inv)).Append('\n');
            void I(string k, IEnumerable<int> v) => b.Append(k).Append(' ').Append(string.Join(",", v)).Append('\n');
            void B(string k, bool[] v) { b.Append(k).Append(' '); foreach (bool x in v) b.Append(x ? '1' : '0'); b.Append('\n'); }
            N("laid", p.laid); N("berries", p.berries); N("berryTotal", p.berryTotal); N("fossils", p.fossils); N("fossilTotal", p.fossilTotal); N("bestRate", p.bestRate); N("seconds", p.seconds);
            N("era", p.era); N("impacts", p.impacts); N("strata", p.strata); N("dailyDone", p.dailyDone); N("dailyBest", p.dailyBest); N("tutorial", p.tutorial);
            b.Append("saved ").Append(p.saved.ToString(inv)).Append('\n'); N("seed", p.seed);
            I("helpers", p.helpers); I("posts", p.posts); I("recipes", p.recipes); I("menu", p.menu); I("trials", p.trials); I("bones", p.bones);
            B("knots", p.knots); B("feats", p.feats); B("stickers", p.stickers); B("story", p.story); B("guests", p.guests); B("seen", p.seen);
            b.Append("stats "); for (int i = 0; i < p.stats.Length; i++) b.Append(i > 0 ? "," : "").Append(p.stats[i].ToString("R", inv)); b.Append('\n');
            N("r.eggs", r.eggs); N("r.laid", r.laid); N("r.seconds", r.seconds); N("r.click", r.click); N("r.auto", r.auto); N("r.value", r.value);
            I("r.own", r.own); B("r.upgrades", r.upgrades);
            return b.Append("end\n").ToString();
        }

        public static bool Read(string text, out Profile p, out Run r)
        {
            p = new Profile(); r = new Run();
            if (string.IsNullOrEmpty(text) || !text.StartsWith(Head, StringComparison.Ordinal) || !text.TrimEnd().EndsWith("end", StringComparison.Ordinal)) return false;
            var map = new Dictionary<string, string>();
            foreach (string line in text.Split('\n'))
            {
                int s = line.IndexOf(' ');
                if (s > 0) map[line.Substring(0, s)] = line.Substring(s + 1).Trim();
            }
            double N(string k, double d = 0) => map.TryGetValue(k, out string v) && double.TryParse(v, NumberStyles.Float, inv, out double x) && !double.IsNaN(x) && !double.IsInfinity(x) ? Math.Max(0, x) : d;
            int W(string k, int max = int.MaxValue) => (int)Math.Min(N(k), max);
            void I(string k, int[] a, int lo, int hi)
            {
                if (!map.TryGetValue(k, out string v)) return;
                string[] q = v.Split(',');
                for (int i = 0; i < a.Length && i < q.Length; i++) if (int.TryParse(q[i], NumberStyles.Integer, inv, out int x)) a[i] = Math.Max(lo, Math.Min(hi, x));
            }
            void B(string k, bool[] a) { if (map.TryGetValue(k, out string v)) for (int i = 0; i < a.Length && i < v.Length; i++) a[i] = v[i] == '1'; }

            p.laid = N("laid"); p.berries = N("berries"); p.berryTotal = N("berryTotal"); p.fossils = N("fossils"); p.fossilTotal = N("fossilTotal"); p.bestRate = N("bestRate"); p.seconds = N("seconds");
            p.era = W("era", Content.Eras.Length - 1); p.impacts = W("impacts"); p.strata = W("strata", Game.StrataMax); p.dailyDone = W("dailyDone"); p.dailyBest = W("dailyBest"); p.tutorial = W("tutorial"); p.seed = (uint)Math.Min(N("seed", 1), uint.MaxValue);
            if (map.TryGetValue("saved", out string sv) && long.TryParse(sv, NumberStyles.Integer, inv, out long t)) p.saved = t;
            I("helpers", p.helpers, 0, Game.HelperMax); I("posts", p.posts, -1, Content.Counter); I("recipes", p.recipes, 0, Game.RecipeMax); I("trials", p.trials, 0, 3); I("bones", p.bones, 0, Game.BonesNeeded);
            p.recipes[0] = Math.Max(1, p.recipes[0]);
            if (map.TryGetValue("menu", out string m))
            {
                p.menu.Clear();
                foreach (string q in m.Split(',')) if (int.TryParse(q, out int x) && x >= 0 && x < p.recipes.Length && p.recipes[x] > 0 && !p.menu.Contains(x)) p.menu.Add(x);
            }
            B("knots", p.knots); B("feats", p.feats); B("stickers", p.stickers); B("story", p.story); B("guests", p.guests); B("seen", p.seen);
            if (map.TryGetValue("stats", out string st)) { string[] q = st.Split(','); for (int i = 0; i < p.stats.Length && i < q.Length; i++) if (double.TryParse(q[i], NumberStyles.Float, inv, out double x)) p.stats[i] = x; }
            r.eggs = N("r.eggs"); r.laid = N("r.laid"); r.seconds = N("r.seconds"); r.click = W("r.click", 9999); r.auto = W("r.auto", 9999); r.value = W("r.value", 999);
            I("r.own", r.own, 0, 9999); B("r.upgrades", r.upgrades);
            return true;
        }
    }
}
