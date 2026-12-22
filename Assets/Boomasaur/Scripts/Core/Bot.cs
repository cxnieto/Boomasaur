using System;

namespace Boom.Core
{
    /// Plays the game the way a sensible person would. Used by the tests to check the pace.
    public sealed class Bot
    {
        public double Cps = 4, Attention = .7, Pause = 1;
        public double LongestWait, LastBuy;
        double clickDebt, think, orderDelay;
        readonly Rng rng = new Rng(99);

        public void Play(Game g, double seconds)
        {
            const double dt = .25;
            for (double t = 0; t < seconds && !g.Finished; t += dt)
            {
                clickDebt += (g.Rules.hot && g.Heat < g.ZoneLow + .08 ? 7 : Cps) * dt * (g.Heat > .9 ? 0 : 1);
                while (clickDebt >= 1) { clickDebt--; g.Touch(); }
                if (g.HitsNeeded > 0 && g.Now != Happening.None && rng.Value() < Attention * .8) g.Hit();
                if (g.Now == Happening.BerryRain || g.Now == Happening.BerryWind) { if (rng.Value() < Attention * .2) g.Catch(); }
                if (g.Now == Happening.Tortoise && rng.Value() < .1) g.Accept();
                if (g.GoldenLeft > 0 && g.GoldenLeft < 10 && rng.Value() < Attention * .2) g.CatchGolden();
                if ((orderDelay -= dt) <= 0) { orderDelay = 5; for (int i = g.Orders.Count - 1; i >= 0; i--) if (rng.Value() < Attention) g.Deliver(i); }
                if ((think -= dt) <= 0) { think = Pause; Shop(g); }
                g.Tick(dt);
                g.Notes.Clear();
            }
        }

        void Shop(Game g)
        {
            for (int guard = 0; guard < 60; guard++)
            {
                double rate = g.SteadyRate + g.PlainTouch * Cps * 1.5, best = double.MaxValue; int pick = -1; double cost = 0;
                void Try(int id, double c, double gain)
                {
                    if (!(gain > 0)) return;
                    double score = Math.Max(0, c - g.R.eggs) / Math.Max(rate, .01) + c / gain;
                    if (score < best) { best = score; pick = id; cost = c; }
                }
                double hand = g.PlainTouch * Cps * 1.5;
                Try(1000, g.ClickCost(), (hand + g.SticksRate) / (1 + g.R.click));
                Try(1001, g.AutoCost(), g.R.auto > 0 ? g.SticksRate / g.R.auto : 1 + g.R.click);
                Try(1002, g.ValueCost, rate);
                for (int b = 0; b < g.R.own.Length; b++) if (g.Room(b) > 0 && g.Visible(b)) Try(b, g.SpeciesCost(b), g.GainOf(b));
                for (int i = 0; i < g.R.upgrades.Length; i++)
                    if (g.UpgradeOpen(i))
                    {
                        UpgradeDef u = Content.Upgrades[i];
                        double gain = u.Kind == UpgradeKind.Species ? g.RateOf(u.Target) : u.Kind == UpgradeKind.All ? g.SteadyRate * .25 : u.Kind == UpgradeKind.Auto ? g.SticksRate * 2 : g.SteadyRate * .01 * Cps * 1.5;
                        Try(100 + i, g.UpgradeCost(i), gain);
                    }
                if (pick < 0 || g.R.eggs < cost) return;
                bool ok = pick == 1000 ? g.BuyClick() : pick == 1001 ? g.BuyAuto() : pick == 1002 ? g.BuyValue() : pick >= 100 ? g.BuyUpgrade(pick - 100) : g.Buy(pick);
                if (!ok) return;
                LongestWait = Math.Max(LongestWait, g.R.seconds - LastBuy);
                LastBuy = g.R.seconds;
            }
        }

        public static void Spend(Game g)
        {
            for (int guard = 0; guard < 400; guard++)
            {
                int bh = -1, br = -1;
                for (int i = 0; i < Content.Helpers.Length; i++) if (g.HelperKnown(i) && g.P.helpers[i] < Game.HelperMax && (bh < 0 || g.HelperCost(i) < g.HelperCost(bh))) bh = i;
                for (int i = 0; i < Content.Recipes.Length; i++) if (g.RecipeKnown(i) && g.P.recipes[i] < Game.RecipeMax && (br < 0 || g.RecipeCost(i) < g.RecipeCost(br))) br = i;
                bool helper = bh >= 0 && (br < 0 || g.HelperCost(bh) <= g.RecipeCost(br));
                if (helper ? !g.Train(bh) : br < 0 || !g.Learn(br)) break;
            }
            foreach (int i in new[] { 18, 10, 4, 0, 1 }) if (g.P.recipes[i] > 0 && !g.P.menu.Contains(i)) { if (g.P.menu.Count >= g.MenuSlots) break; g.Serve(i); }
            for (bool any = true; any;)
            {
                any = false; int b = -1;
                for (int i = 0; i < 40; i++) if (g.KnotOpen(i) && (b < 0 || Content.Knots[i].Cost < Content.Knots[b].Cost)) b = i;
                if (b >= 0) any = g.Tie(b);
            }
            while (g.Dig()) { }
            g.Travel(g.ErasOpen - 1);
        }
    }
}
