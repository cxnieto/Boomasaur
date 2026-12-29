using System;

namespace Boom.Core
{
    /// Finds everybody a place to stand, so the herds do not grow through each other.
    public static class Spread
    {
        /// The first `still` circles are things that never move. The rest slide apart, the big ones less than the small ones, and stay on the island.
        public static void Settle(double[] x, double[] y, double[] r, int still, int rounds = 220)
        {
            int n = x.Length;
            var homeX = (double[])x.Clone();
            var homeY = (double[])y.Clone();
            for (int k = 0; k < rounds; k++)
            {
                double pull = 0.03 * (1.0 - (double)k / rounds);
                for (int i = still; i < n; i++)
                {
                    x[i] += (homeX[i] - x[i]) * pull;
                    y[i] += (homeY[i] - y[i]) * pull;
                }
                for (int i = 0; i < n; i++)
                    for (int j = Math.Max(i + 1, still); j < n; j++)
                    {
                        double dx = x[j] - x[i], dy = y[j] - y[i], d = Math.Sqrt(dx * dx + dy * dy), over = r[i] + r[j] - d;
                        if (over <= 0) continue;
                        if (d < 1e-6) { dx = Math.Cos(j * 2.4); dy = Math.Sin(j * 2.4); d = 1; }
                        double share = i < still ? 0 : r[j] * r[j] / (r[i] * r[i] + r[j] * r[j]);
                        dx *= over / d * 0.6;
                        dy *= over / d * 0.6;
                        x[i] -= dx * share;
                        y[i] -= dy * share;
                        x[j] += dx * (1 - share);
                        y[j] += dy * (1 - share);
                    }
                for (int i = still; i < n; i++) Shore(ref x[i], ref y[i]);
            }
        }

        public const double Wide = 11.6, Deep = 6.9, Middle = 1.7;

        static void Shore(ref double x, ref double y)
        {
            double a = x / Wide, b = (y - Middle) / Deep, d = Math.Sqrt(a * a + b * b);
            if (d <= 1) return;
            x = a / d * Wide;
            y = b / d * Deep + Middle;
        }
    }
}
