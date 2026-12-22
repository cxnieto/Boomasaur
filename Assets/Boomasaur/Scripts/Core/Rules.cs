using System;
using System.Globalization;

namespace Boom.Core
{
    [Serializable]
    public sealed class Rules
    {
        public bool noSpecies, hot, thieves;
        public int maxOwned, banned, orders = 1;
        public double growth = Economy.Growth, valleyRate = 1;
    }

    public sealed class Rng
    {
        public uint State;
        public Rng(uint seed) { State = seed == 0 ? 0x9E3779B9 : seed; }
        public uint Next() { State ^= State << 13; State ^= State >> 17; State ^= State << 5; return State; }
        public double Value() => (Next() >> 4) / 268435456.0;
        public double Range(double a, double b) => a + (b - a) * Value();
        public int Pick(int n) => (int)(Next() % (uint)n);
    }

    public static class Economy
    {
        public const double Growth = 1.15;

        public static double Price(double baseCost, double growth, int owned, int amount, double discount)
        {
            double first = baseCost * Math.Pow(growth, owned);
            double sum = amount == 1 ? first : first * (Math.Pow(growth, amount) - 1) / (growth - 1);
            return Math.Ceiling(sum * discount);
        }

        public static int Affordable(double money, double baseCost, double growth, int owned, double discount)
        {
            double first = baseCost * Math.Pow(growth, owned) * discount;
            if (!(money >= first)) return 0;
            int n = (int)Math.Floor(Math.Log(money * (growth - 1) / first + 1) / Math.Log(growth) + 1e-9);
            while (n > 0 && Price(baseCost, growth, owned, n, discount) > money) n--;
            return Math.Max(n, 0);
        }

        public static double FossilsFor(double laid) => laid < 1e9 ? 0 : Math.Floor(Math.Pow(laid / 1e9, .22));
    }

    public enum NumberStyle { Short, Words, Scientific }

    public static class Numbers
    {
        static readonly string[] tiny = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
        static readonly string[] words = { "", " thousand", " million", " billion", " trillion", " quadrillion", " quintillion", " sextillion", " septillion", " octillion", " nonillion", " decillion" };

        public static string Format(double v, NumberStyle style = NumberStyle.Short)
        {
            var c = CultureInfo.InvariantCulture;
            if (double.IsNaN(v) || double.IsInfinity(v)) return "MAX";
            if (v < 0) return "-" + Format(-v, style);
            if (v < 1000) return (v < 10 && v != Math.Floor(v)) ? (Math.Floor(v * 10) / 10).ToString("0.#", c) : Math.Floor(v).ToString("0", c);
            if (style != NumberStyle.Short && v < 1e6) return Math.Floor(v).ToString("#,0", c);
            int e = (int)Math.Floor(Math.Log10(v) / 3);
            double s = v / Math.Pow(1000, e);
            if (s >= 1000) { s /= 1000; e++; } else if (s < 1) { s *= 1000; e--; }
            if (style == NumberStyle.Scientific || e >= tiny.Length) return v.ToString("0.00e+0", c);
            return (Math.Floor(s * 100 + 1e-7) / 100).ToString("0.##", c) + (style == NumberStyle.Words ? words[e] : tiny[e]);
        }

        public static string Time(double s)
        {
            if (s < 60) return $"{(int)s} s";
            if (s < 3600) return $"{(int)s / 60} min {(int)s % 60:00} s";
            if (s < 86400) return $"{(int)(s / 3600)} h {(int)(s / 60) % 60:00} min";
            return $"{(int)(s / 86400)} d {(int)(s / 3600) % 24} h";
        }
    }
}
