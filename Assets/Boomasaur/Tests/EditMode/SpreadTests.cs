using System;
using Boom.Core;
using NUnit.Framework;

public class SpreadTests
{
    static (double[] x, double[] y, double[] r) FullValley()
    {
        int n = 2 + Content.Species.Length * 4;
        double[] x = new double[n], y = new double[n], r = new double[n];
        (x[0], y[0], r[0]) = (0, -0.3, 1.7);
        (x[1], y[1], r[1]) = (6.6, -4.2, 1.3);
        for (int s = 0; s < Content.Species.Length; s++)
            for (int k = 0; k < 4; k++)
            {
                int i = 2 + s * 4 + k;
                double a = k * 2.3 + s;
                x[i] = Content.Species[s].X + (k == 0 ? 0 : Math.Cos(a) * 1.35);
                y[i] = Content.Species[s].Y + (k == 0 ? 0 : Math.Sin(a) - 0.35);
                r[i] = k == 0 ? 0.6 + s * 0.045 : 0.45;
            }
        return (x, y, r);
    }

    static double Overlap(double[] x, double[] y, double[] r)
    {
        double sum = 0;
        for (int i = 0; i < x.Length; i++)
            for (int j = i + 1; j < x.Length; j++)
                sum += Math.Max(0, r[i] + r[j] - Math.Sqrt((x[i] - x[j]) * (x[i] - x[j]) + (y[i] - y[j]) * (y[i] - y[j])));
        return sum;
    }

    [Test]
    public void AFullValleyStopsOverlapping()
    {
        var (x, y, r) = FullValley();
        double before = Overlap(x, y, r);
        Spread.Settle(x, y, r, 2);
        Assert.Less(Overlap(x, y, r), before * 0.03);
    }

    [Test]
    public void NobodyLeavesTheIslandOrMovesTheNest()
    {
        var (x, y, r) = FullValley();
        var was = ((double[])x.Clone(), (double[])y.Clone());
        Spread.Settle(x, y, r, 2);
        Assert.AreEqual(0.0, x[0], 1e-9);
        Assert.AreEqual(-4.2, y[1], 1e-9);
        for (int i = 2; i < x.Length; i++)
        {
            double a = x[i] / Spread.Wide, b = (y[i] - Spread.Middle) / Spread.Deep;
            Assert.LessOrEqual(a * a + b * b, 1.0001);
            Assert.Less(Math.Sqrt(Math.Pow(x[i] - was.Item1[i], 2) + Math.Pow(y[i] - was.Item2[i], 2)), 4.5, "dinosaur " + i + " went too far from its herd");
        }
    }

    [Test]
    public void TwoOnTheSameSpotStillPart()
    {
        double[] x = { 3, 3 }, y = { 2, 2 }, r = { 1, 1 };
        Spread.Settle(x, y, r, 0);
        Assert.Greater(Math.Abs(x[0] - x[1]) + Math.Abs(y[0] - y[1]), 1.9);
    }
}
