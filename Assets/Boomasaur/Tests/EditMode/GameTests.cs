using System;
using System.Linq;
using Boom.Core;
using NUnit.Framework;

public class GameTests
{
    static Game New(double eggs = 0)
    {
        var g = new Game(new Profile(), new Run(), 7);
        g.R.eggs = eggs;
        return g;
    }

    [Test] public void ContentHasThePromisedSize()
    {
        Assert.AreEqual(15, Content.Species.Length);
        Assert.AreEqual(100, Content.Upgrades.Length);
        Assert.AreEqual(6, Content.Eras.Length);
        Assert.AreEqual(12, Content.Helpers.Length);
        Assert.AreEqual(20, Content.Recipes.Length);
        Assert.AreEqual(10, Content.Happenings.Length);
        Assert.AreEqual(40, Content.Knots.Length);
        Assert.AreEqual(8, Content.Trials.Length);
        Assert.AreEqual(60, Content.Feats.Length);
        Assert.AreEqual(36, Content.Stickers.Length);
        Assert.AreEqual(6, Content.Story.Length);
    }

    [Test] public void NamesAreUnique()
    {
        Assert.AreEqual(100, Content.Upgrades.Select(u => u.Name).Distinct().Count());
        Assert.AreEqual(60, Content.Feats.Select(u => u.Name).Distinct().Count());
        Assert.AreEqual(40, Content.Knots.Select(u => u.Name).Distinct().Count());
        Assert.AreEqual(36, Content.Stickers.Distinct().Count());
    }

    [Test] public void HappeningsAreIndexedByTheirId()
    {
        for (int i = 0; i < Content.Happenings.Length; i++) Assert.AreEqual(i + 1, (int)Content.Happenings[i].Id);
    }

    [Test] public void EverySpeciesHasOneHomeEra()
    {
        Assert.IsTrue(Content.Eras.SelectMany(w => w.Home).OrderBy(x => x).SequenceEqual(Enumerable.Range(0, 15)));
    }

    [Test] public void FirstPricesAreTheOriginalOnes()
    {
        var g = New();
        Assert.AreEqual(15, g.ClickCost()); Assert.AreEqual(100, g.AutoCost()); Assert.AreEqual(1000, g.ValueCost);
        double[] cost = { 500, 5000, 60000, 700000, 8000000 }, rate = { 3, 20, 150, 1000, 7000 };
        for (int i = 0; i < 5; i++) { Assert.AreEqual(cost[i], g.SpeciesCost(i)); Assert.AreEqual(rate[i], Content.Species[i].Rate); }
    }

    [Test] public void TappingEarnsAndCounts()
    {
        var g = New();
        for (int i = 0; i < 5; i++) g.Touch();
        Assert.GreaterOrEqual(g.R.eggs, 5);
        Assert.AreEqual(5, g.P.stats[(int)Stat.Clicks]);
        Assert.AreEqual(5, g.Combo);
    }

    [Test] public void ComboFadesWhenYouStop()
    {
        var g = New(); g.Touch(); g.Tick(1); Assert.AreEqual(1, g.Combo); g.Tick(1); Assert.AreEqual(0, g.Combo);
    }

    [Test] public void RhythmGoesGoldenAndGreedBurns()
    {
        var g = New();
        int n = 0;
        while (!g.Golden && n++ < 40) g.Touch();
        Assert.IsTrue(g.Golden);
        while (g.Burning <= 0 && n++ < 80) g.Touch();
        Assert.Greater(g.Burning, 0);
        Assert.Less(g.TouchValue, g.PlainTouch);
        g.Tick(8);
        Assert.AreEqual(0, g.Heat, 1e-6);
        Assert.LessOrEqual(g.Burning, 0);
    }

    [Test] public void GoldenIsWorthMore()
    {
        var g = New(); double plain = g.TouchValue; g.Heat = .7; Assert.AreEqual(plain * 2, g.TouchValue, 1e-9);
    }

    [Test] public void HoldingNeverBurns()
    {
        var g = New();
        for (int i = 0; i < 2000; i++) { if (i % 5 == 0) g.Touch(true); g.Tick(.05); Assert.LessOrEqual(g.Burning, 0); }
    }

    [Test] public void CannotBuyWhatYouCannotPay()
    {
        var g = New(499); Assert.IsFalse(g.Buy(0)); Assert.AreEqual(499, g.R.eggs); Assert.AreEqual(0, g.R.own[0]);
        g.R.eggs = 500; Assert.IsTrue(g.Buy(0)); Assert.AreEqual(0, g.R.eggs);
    }

    [Test] public void BulkCostsTheSameAsOneByOne()
    {
        double sum = 0; for (int i = 0; i < 10; i++) sum += 500 * Math.Pow(1.15, 3 + i);
        Assert.AreEqual(Math.Ceiling(sum), Economy.Price(500, 1.15, 3, 10, 1), 1);
    }

    [TestCase(499, 0)] [TestCase(500, 1)] [TestCase(1074, 1)] [TestCase(1075, 2)] [TestCase(1e6, 40)]
    public void MaxBuyIsExact(double money, int expected)
    {
        int n = Economy.Affordable(money, 500, 1.15, 0, 1);
        Assert.AreEqual(expected, n);
        if (n > 0) Assert.LessOrEqual(Economy.Price(500, 1.15, 0, n, 1), money);
        Assert.Greater(Economy.Price(500, 1.15, 0, n + 1, 1), money);
    }

    [Test] public void BuildingsBakeOverTime()
    {
        var g = New(500); g.Buy(0); double rate = g.PerSecond; Assert.Greater(rate, 0); g.Tick(10); Assert.AreEqual(rate * 10, g.R.eggs, rate * .3);
    }

    [Test] public void UpgradesDoubleTheirBuilding()
    {
        var g = New(1e9); g.Buy(0); double r = g.RateOf(0); Assert.IsTrue(g.UpgradeOpen(0)); Assert.IsFalse(g.UpgradeOpen(1));
        Assert.IsTrue(g.BuyUpgrade(0)); Assert.AreEqual(r * 2, g.RateOf(0), 1e-9); Assert.IsFalse(g.BuyUpgrade(0));
    }

    [Test] public void GainPreviewIsTruthful()
    {
        var g = New(1e12); g.Buy(1, 24); double gain = g.GainOf(1), before = g.SteadyRate; g.Buy(1); Assert.AreEqual(before + gain, g.SteadyRate, before * 1e-9);
    }

    [Test] public void AwayPaysUpToEightHours()
    {
        var g = New(500); g.Buy(0); double r = g.SteadyRate;
        Assert.AreEqual(r * 3600, g.Away(3600), 1e-6); Assert.AreEqual(r * 8 * 3600, g.Away(1e7), 1e-6); Assert.AreEqual(0, g.Away(-50));
    }

    [Test] public void GuestsArriveWaitAndLeave()
    {
        var g = New(); g.R.laid = 1000; g.Tick(40); Assert.GreaterOrEqual(g.Orders.Count, 1);
        for (int i = 0; i < 400; i++) { g.Tick(1); Assert.LessOrEqual(g.Orders.Count, Game.OrderSlots); Assert.AreEqual(g.Orders.Count, g.Orders.Select(o => o.guest).Distinct().Count()); }
        Assert.Greater(g.P.stats[(int)Stat.Missed], 0);
    }

    [Test] public void DeliveringPaysMoreThanItCosts()
    {
        var g = New(1e6); g.R.laid = 1000; g.Tick(40); Order o = g.Orders[0]; double before = g.R.eggs;
        Assert.Greater(o.pay, o.need); Assert.IsTrue(g.Deliver(0)); Assert.AreEqual(before + o.pay - o.need, g.R.eggs, 1e-6); Assert.GreaterOrEqual(g.P.berries, 1);
    }

    [Test] public void HelpersWorkOnlyWherePosted()
    {
        var g = New(1e6); g.Buy(0); Assert.IsTrue(g.Train(0)); Assert.AreEqual(0, g.P.posts[0]);
        double with = g.RateOf(0); g.Post(0, -1); Assert.Less(g.RateOf(0), with);
        double touch = g.PlainTouch; g.Post(0, Content.Touch); Assert.Greater(g.PlainTouch, touch);
    }

    [Test] public void OnePersonPerPost()
    {
        var g = New(1e7); g.Buy(0); g.Buy(3); g.P.berries = 1000; g.Train(0); g.Train(1);
        g.Post(1, 0); Assert.AreEqual(-1, g.P.posts[0]); Assert.AreEqual(0, g.P.posts[1]);
    }

    [Test] public void MenuHasLimitedRoom()
    {
        var g = New(); g.P.berries = 1e5; for (int i = 1; i < 6; i++) Assert.IsTrue(g.Learn(i));
        Assert.AreEqual(1, g.P.menu.Count); Assert.IsTrue(g.Serve(1)); Assert.IsFalse(g.Serve(2)); Assert.IsTrue(g.Serve(0)); Assert.IsTrue(g.Serve(2));
    }

    static Game Late(double laid = 1e12)
    {
        var g = New(); g.R.laid = laid;
        for (int i = 0; i < 10; i++) g.R.own[i] = 30;
        g.Touchup();
        return g;
    }

    [Test] public void TheMeteorEndsEverything()
    {
        var g = Late(); Impact hit = g.Strike(new[] { new Spot(0, 0) }, .5);
        Assert.GreaterOrEqual(hit.Fossils, 1); Assert.AreEqual(hit.Fossils, g.P.fossils); Assert.AreEqual(1, g.P.impacts);
        foreach (int o in g.R.own) Assert.AreEqual(0, o);
        Assert.AreEqual(0, g.Strike(new[] { new Spot(0, 0) }, 1).Fossils); Assert.AreEqual(1, g.P.impacts);
    }

    [Test] public void AimingWellPaysMore()
    {
        var g = Late(1e15); double miss = g.Aim(new[] { new Spot(99, 99) }, .5).Fossils, good = g.Aim(g.BestAim(), .5).Fossils, perfect = g.Aim(g.BestAim(), 1).Fossils;
        Assert.AreEqual(g.FossilBase, miss); Assert.Greater(good, miss); Assert.Greater(perfect, good); Assert.LessOrEqual(perfect, g.FossilBase * 1.7 + 1);
    }

    [Test] public void OnlyThreeCratersCount()
    {
        var g = Late(); var many = Enumerable.Range(0, 200).Select(i => new Spot(-10 + i % 20, -3 + i / 20)).ToArray();
        Assert.AreEqual(g.Aim(many.Take(3).ToArray(), 1).Cover, g.Aim(many, 1).Cover);
    }

    [Test] public void AmberSavesOneSpecies()
    {
        var g = Late(); g.R.own[4] = 80; g.R.upgrades[20] = true; g.Strike(g.BestAim(), 1, new[] { 4, 5, 6 });
        Assert.AreEqual(25, g.R.own[4]); Assert.IsTrue(g.R.upgrades[20]); Assert.AreEqual(0, g.R.own[5]); Assert.AreEqual(0, g.R.own[6]);
    }

    [Test] public void HitHerdsLeaveBonesForTheMuseum()
    {
        var g = Late(); SpeciesDef s = Content.Species[2]; double before = g.Legacy;
        for (int i = 0; i < 6; i++) { g.R.laid = 1e12; g.R.own[2] = 25; g.R.own[1] = 5; g.Strike(new[] { new Spot(s.X, s.Y) }, 1); }
        Assert.AreEqual(Game.BonesNeeded, g.P.bones[2]); Assert.AreEqual(0, g.P.bones[1]); Assert.AreEqual(1, g.Skeletons); Assert.Greater(g.Legacy, before);
    }

    [Test] public void HerdsGrowUp() { Assert.AreEqual(0, Game.Stage(1)); Assert.AreEqual(1, Game.Stage(10)); Assert.AreEqual(2, Game.Stage(50)); }

    [Test] public void NoTwoHerdsShareASpot()
    {
        foreach (SpeciesDef a in Content.Species) foreach (SpeciesDef b in Content.Species) if (a.Key != b.Key) Assert.Greater(Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)), 1.4, a.Key + b.Key);
    }

    [Test] public void NextDoughHintIsRight()
    {
        var g = New(); foreach (double d in new[] { 1.0, 2, 5, 40, 300 }) { g.R.laid = g.EggsForFossils(d); Assert.GreaterOrEqual(g.FossilBase, d); }
    }

    [Test] public void SkillsNeedTheOneBefore()
    {
        var g = New(); g.P.fossils = 1e5; Assert.IsFalse(g.Tie(1)); Assert.IsTrue(g.Tie(0)); Assert.IsTrue(g.Tie(1)); Assert.IsFalse(g.Tie(1));
        for (int i = 0; i < 40; i++) g.Tie(i); Assert.AreEqual(40, Game.Count(g.P.knots));
    }

    [Test] public void SkillsHelpTheNextAge()
    {
        var g = Late(); for (int i = 0; i < 40; i++) g.P.knots[i] = true; g.Touchup(); Assert.AreEqual(3, g.AmberSlots); Assert.Greater(g.CraterSize(0, 1), 5);
        g.Strike(g.BestAim(), 1, new[] { 0, 1, 2 }); Assert.AreEqual(5000, g.R.eggs); Assert.AreEqual(15, g.R.own[1]);
    }

    [Test] public void TablesOpenWithLifetimeBaking()
    {
        var g = New(); Assert.IsFalse(g.Travel(1)); g.P.laid = 6e6; Assert.IsTrue(g.Travel(1)); Assert.IsFalse(g.Travel(2)); g.Tick(.1);
        Assert.AreEqual(2, g.P.stats[(int)Stat.Eras]);
    }

    [Test] public void GoldenEggAlwaysGivesSomething()
    {
        for (uint s = 1; s < 60; s++)
        {
            var g = new Game(new Profile(), new Run(), s); g.R.own[0] = 5; g.GoldenLeft = 5;
            double m = g.R.eggs, berries0 = g.P.berries; Assert.IsNotNull(g.CatchGolden());
            Assert.IsTrue(g.R.eggs > m || g.P.berries > berries0 || g.Buffs.Count > 0); Assert.IsNull(g.CatchGolden());
        }
    }

    [Test] public void EveryHappeningEnds([Range(1, 10)] int h)
    {
        var g = New(1e6); g.R.own[0] = 10; g.R.laid = 1e4; g.Begin((Happening)h); for (int i = 0; i < 65; i++) { g.Tick(1); if (g.Now != (Happening)h) return; }
        Assert.Fail("still going");
    }

    [Test] public void ShooingThievesReturnsWhatTheyTook()
    {
        var g = New(1e6); g.R.own[0] = 1; g.Begin(Happening.Thieves); g.Tick(5); Assert.Greater(g.Stolen, 0);
        double floor = g.R.eggs + g.Stolen; while (g.Now == Happening.Thieves) g.Hit(); Assert.GreaterOrEqual(g.R.eggs, floor);
    }

    [Test] public void FuseHalvesThenDoubles()
    {
        var g = New(); g.R.own[0] = 10; double r = g.PerSecond; g.Begin(Happening.Rockslide); Assert.AreEqual(r / 2, g.PerSecond, 1e-9);
        while (g.Now == Happening.Rockslide) g.Hit(); Assert.AreEqual(r * 2, g.PerSecond, r * .1);
    }

    [Test] public void TrialsIgnoreYourHelpAndDoNotTouchYourTown()
    {
        var p = new Profile(); for (int i = 0; i < 40; i++) p.knots[i] = true; p.fossilTotal = 1e6;
        var g = Game.ForTrial(p, 7); g.R.eggs = 500; g.Buy(0); Assert.AreEqual(3, g.PerSecond, 1e-9);
        g.Touch(); g.Tick(5); Assert.AreEqual(0, p.stats[(int)Stat.Clicks]); Assert.AreEqual(0, p.laid);
    }

    [Test] public void TrialRulesHold()
    {
        var a = Game.ForTrial(new Profile(), 0); a.R.eggs = 1e9; Assert.IsFalse(a.Buy(0));
        var b = Game.ForTrial(new Profile(), 1); b.R.eggs = 1e9; Assert.IsFalse(b.Buy(0, 11)); Assert.IsTrue(b.Buy(0, 10)); Assert.IsFalse(b.Buy(0));
        var c = Game.ForTrial(new Profile(), 2); c.R.eggs = 1e9; Assert.IsFalse(c.Buy(2)); Assert.IsTrue(c.Buy(3)); Assert.IsTrue(c.Visible(3) && !c.Visible(0));
        var d = Game.ForTrial(new Profile(), 3); Assert.AreEqual(0, d.TouchValue);
    }

    [Test, Timeout(900000)] public void EveryTrialCanEarnGold([Range(0, 7)] int i)
    {
        var g = Game.ForTrial(new Profile(), i); new Bot().Play(g, 7200);
        Assert.IsTrue(g.Finished, "not finished"); Assert.AreEqual(3, Game.Medal(i, g.R.seconds), $"took {g.R.seconds:0} s");
        Assert.AreEqual(3, g.Claim(1)); Assert.AreEqual(3, g.P.trials[i]);
    }

    [Test, Timeout(900000)] public void AMonthOfDailiesIsPlayable()
    {
        for (int d = 20800; d < 20830; d++) { var g = Game.ForDaily(new Profile(), d); new Bot().Play(g, 3600); Assert.IsTrue(g.Finished, $"day {d}"); Assert.IsNotEmpty(Game.Describe(g.Rules)); }
    }

    [Test] public void DailyIsTheSameForEveryoneAndPaysOnce()
    {
        var a = Game.ForDaily(new Profile(), 20810); var b = Game.ForDaily(new Profile(), 20810);
        Assert.AreEqual(a.Goal, b.Goal); Assert.AreEqual(Game.Describe(a.Rules), Game.Describe(b.Rules));
        a.Finished = true; Assert.AreEqual(30, a.Claim(20810)); Assert.AreEqual(0, a.Claim(20810)); Assert.AreEqual(1, a.P.stats[(int)Stat.Dailies]);
    }

    [TestCase(1u)] [TestCase(5u)] [TestCase(8u)] [TestCase(12u)] public void TheTownNeverStalls(uint seed)
    {
        var p = new Profile(); var g = new Game(p, new Run(), seed); var bot = new Bot(); double last = 0; int eraAt = 0;
        for (double t = 0; t < 2.4 * 3600; t += 60)
        {
            bot.Play(g, 60); Bot.Spend(g);
            if (g.ErasOpen == 6 && eraAt == 0) eraAt = (int)t;
            if (g.FossilBase >= Math.Max(4, p.fossilTotal * .6) && t - last > 480) { g.Strike(g.BestAim(), .8, new[] { Array.FindLastIndex(g.R.own, o => o > 0) }); last = t; bot.LastBuy = 0; }
        }
        Assert.Less(bot.LongestWait, 420); Assert.AreEqual(6, g.ErasOpen); Assert.Greater(eraAt, 3600); Assert.Greater(p.impacts, 3); Assert.Greater(Game.Count(p.feats), 30);
        Assert.IsFalse(double.IsInfinity(p.laid) || double.IsNaN(p.laid));
    }

    [Test, Timeout(900000)] public void ACalmPlayerAlsoGetsSomewhere()
    {
        var p = new Profile(); var g = new Game(p, new Run(), 8); var bot = new Bot { Cps = 1, Attention = .3, Pause = 15 }; bot.Play(g, 1800);
        Assert.GreaterOrEqual(g.ErasOpen, 2); Assert.Less(bot.LongestWait, 240);
    }

    [Test] public void FossilsKeepAUseWhenTheRecordIsFull()
    {
        var p = new Profile { fossils = 1e6 }; var g = new Game(p, new Run(), 3);
        Assert.IsFalse(g.StrataOpen); Assert.IsFalse(g.Dig());
        for (int i = 0; i < p.knots.Length; i++) p.knots[i] = true;
        double before = g.Legacy, cost = g.StrataCost;
        Assert.IsTrue(g.Dig()); Assert.AreEqual(1e6 - cost, p.fossils); Assert.AreEqual(before * Game.StrataPower, g.Legacy, before * 1e-9); Assert.Greater(g.StrataCost, cost);
        Assert.IsTrue(Codec.Read(Codec.Write(p, g.R), out Profile q, out _)); Assert.AreEqual(1, q.strata);
    }

    [Test] public void SaveComesBackIdentical()
    {
        var p = new Profile(); var g = new Game(p, new Run(), 3); new Bot().Play(g, 900); Bot.Spend(g); p.saved = 638712345678901234; p.trials[2] = 2; p.era = 1;
        string s = Codec.Write(p, g.R); Assert.IsTrue(Codec.Read(s, out Profile q, out Run r)); Assert.AreEqual(s, Codec.Write(q, r));
        Assert.AreEqual(g.SteadyRate, new Game(q, r, 1).SteadyRate, g.SteadyRate * 1e-12);
    }

    [Test] public void BrokenSavesAreRefusedNotTrusted()
    {
        string s = Codec.Write(new Profile(), new Run());
        Assert.IsFalse(Codec.Read(null, out _, out _)); Assert.IsFalse(Codec.Read("{}", out _, out _)); Assert.IsFalse(Codec.Read(s.Substring(0, s.Length / 2), out _, out _));
        Assert.IsTrue(Codec.Read(s.Replace("berries 0", "berries NaN").Replace("era 0", "era 99"), out Profile p, out _)); Assert.AreEqual(0, p.berries); Assert.AreEqual(5, p.era);
    }

    [TestCase(0, "0")] [TestCase(999.9, "999")] [TestCase(1000, "1K")] [TestCase(1550, "1.55K")] [TestCase(2500000, "2.5M")] [TestCase(7e12, "7T")] [TestCase(999999, "999.99K")]
    public void ShortNumbers(double v, string s) => Assert.AreEqual(s, Numbers.Format(v));

    [Test] public void OtherNumberStyles()
    {
        Assert.AreEqual("2.5 million", Numbers.Format(2.5e6, NumberStyle.Words)); Assert.AreEqual("12,345", Numbers.Format(12345, NumberStyle.Words));
        Assert.AreEqual("2.50e+6", Numbers.Format(2.5e6, NumberStyle.Scientific)); Assert.AreEqual("MAX", Numbers.Format(double.PositiveInfinity));
        Assert.AreEqual("1 h 05 min", Numbers.Time(3900));
    }
}
