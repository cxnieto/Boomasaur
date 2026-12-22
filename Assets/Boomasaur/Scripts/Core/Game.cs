using System;
using System.Collections.Generic;

namespace Boom.Core
{
    public enum NoteKind { Feat, Sticker, Era, Guest, GuestLeft, Served, Burnt, Golden, GoldenGone, Happening, HappeningWon, HappeningLost, Goal, Buff }

    public readonly struct Note
    {
        public readonly NoteKind Kind;
        public readonly int Id;
        public readonly double Value;
        public readonly string Text;
        public Note(NoteKind kind, int id, double value, string text) { Kind = kind; Id = id; Value = value; Text = text; }
    }

    public readonly struct Tap
    {
        public readonly double Value;
        public readonly bool Lucky, Golden, Burnt, Echo;
        public Tap(double value, bool lucky, bool golden, bool burnt, bool echo) { Value = value; Lucky = lucky; Golden = golden; Burnt = burnt; Echo = echo; }
    }

    public readonly struct Spot
    {
        public readonly double X, Y;
        public Spot(double x, double y) { X = x; Y = y; }
    }

    public readonly struct Impact
    {
        public readonly double Fossils, Cover;
        public readonly bool Perfect;
        public readonly bool[] Hit;
        public Impact(double fossils, double cover, bool perfect, bool[] hit) { Fossils = fossils; Cover = cover; Perfect = perfect; Hit = hit; }
    }

    public enum Mode { Valley, Trial, Daily }

    public sealed class Game
    {
        public const int HelperMax = 25, RecipeMax = 5, OrderSlots = 3;
        const double heatStep = .05, heatCool = .2, burnTime = 3, comboHold = 1.5;

        public readonly Profile P;
        public Run R;
        public readonly Rules Rules;
        public readonly Mode Mode;
        public readonly int Trial;
        public readonly double Goal;
        public readonly Rng Rng;
        public readonly List<Order> Orders = new List<Order>();
        public readonly List<Buff> Buffs = new List<Buff>();
        public readonly Queue<Note> Notes = new Queue<Note>();

        public double Heat, Burning, GoldenLeft, HappeningLeft, HappeningTotal, Stolen, Offer;
        public int Combo, Hits, HitsNeeded, Caught;
        public Happening Now;
        public bool Finished;

        readonly double[] perk = new double[Enum.GetValues(typeof(Perk)).Length];
        readonly double[] rates = new double[Content.Species.Length];
        double comboLeft, orderIn = 20, goldenIn = 75, happeningIn = 170, snatchIn, autoRate, touchBase, valley;
        bool dirty = true;

        public Game(Profile p, Run r, uint seed) : this(p, r, seed, Mode.Valley, -1, new Rules(), 0) { }

        public Game(Profile p, Run r, uint seed, Mode mode, int trial, Rules rules, double goal)
        {
            P = p; R = r; Rng = new Rng(seed); Mode = mode; Trial = trial; Rules = rules; Goal = goal;
        }

        public static Game ForTrial(Profile p, int i) => new Game(p, new Run(), (uint)(7919 * (i + 1)), Mode.Trial, i, Content.Trials[i].Rules, Content.Trials[i].Goal);

        public static Game ForDaily(Profile p, int day)
        {
            var rng = new Rng((uint)(day * 2654435761L % 4294967291L));
            for (int i = 0; i < 4; i++) rng.Next();
            var rules = new Rules();
            int a = rng.Pick(5), b = (a + 1 + rng.Pick(4)) % 5;
            foreach (int x in new[] { a, b })
                switch (x)
                {
                    case 0: rules.maxOwned = 15 + 5 * rng.Pick(3); break;
                    case 1: rules.banned = 1 + rng.Pick(2); break;
                    case 2: rules.orders = 3; break;
                    case 3: rules.growth = 1.18 + .02 * rng.Pick(3); break;
                    case 4: rules.thieves = true; break;
                }
            return new Game(p, new Run(), rng.Next(), Mode.Daily, -1, rules, 1e7 * Math.Pow(10, rng.Pick(2)));
        }

        public static string Describe(Rules r)
        {
            var s = new List<string>();
            if (r.maxOwned > 0) s.Add($"At most {r.maxOwned} of each species.");
            if (r.banned > 0) s.Add(r.banned == 1 ? "No Compsognathus." : r.banned == 2 ? "No Compsognathus or Protoceratops." : "No Compsognathus, Protoceratops or Pachycephalosaurus.");
            if (r.orders > 1) s.Add($"Guests pay {r.orders} times more.");
            if (r.growth > Economy.Growth) s.Add("Prices climb faster.");
            if (r.thieves) s.Add("Thieves, all day long.");
            return string.Join(" ", s);
        }

        public bool Home => Mode == Mode.Valley;

        // ---- numbers ----------------------------------------------------------

        public void Touchup() => dirty = true;

        public double PerkOf(Perk p) { Refresh(); return perk[(int)p]; }

        void Refresh()
        {
            if (!dirty) return;
            dirty = false;
            Array.Clear(perk, 0, perk.Length);
            if (Home)
            {
                for (int i = 0; i < P.knots.Length; i++) if (P.knots[i]) perk[(int)Content.Knots[i].Perk] += Content.Knots[i].Power;
                foreach (int i in P.menu) perk[(int)Content.Recipes[i].Perk] += RecipePower(i, P.recipes[i]);
                EraDef w = Content.Eras[P.era];
                perk[(int)w.Perk] += w.Power;
                double help = 1 + perk[(int)Perk.Helper];
                for (int i = 0; i < P.helpers.Length; i++)
                    if (P.helpers[i] > 0 && P.posts[i] >= 0) perk[(int)Content.Helpers[i].Perk] += Content.Helpers[i].Power * P.helpers[i] * help;
            }

            double value = Math.Pow(2, R.value);
            valley = value * (1 + perk[(int)Perk.All]) * Rules.valleyRate * (Rules.hot ? .5 : 1) * Legacy;
            double share = 0, sticks = 1;
            for (int i = 0; i < R.upgrades.Length; i++)
            {
                if (!R.upgrades[i]) continue;
                UpgradeDef u = Content.Upgrades[i];
                if (u.Kind == UpgradeKind.All) valley *= u.Power;
                else if (u.Kind == UpgradeKind.Touch) share += u.Power;
                else if (u.Kind == UpgradeKind.Auto) sticks *= u.Power;
            }

            double sum = 0;
            for (int b = 0; b < rates.Length; b++) sum += rates[b] = RateFor(b, R.own[b]);
            double touch = (1 + perk[(int)Perk.Click]) * PostPower(Content.Touch);
            double plain = (1 + R.click) * value * Legacy;
            touchBase = (plain + share * sum) * touch;
            autoRate = R.auto * plain * sticks * (1 + perk[(int)Perk.Auto]);
        }

        public double Legacy => Home ? (1 + .01 * P.fossilTotal) * (1 + .01 * Count(P.feats) + .02 * Count(P.stickers) + .05 * Skeletons + MedalBonus) * Math.Pow(StrataPower, P.strata) : 1;
        double MedalBonus { get { double s = 0; foreach (int m in P.trials) s += m == 0 ? 0 : .05 + .05 * m; return s; } }

        double RateFor(int b, int own)
        {
            if (own <= 0) return 0;
            double m = own * Content.Species[b].Rate * valley;
            for (int t = 0; t < 5; t++) if (R.upgrades[b * 5 + t]) m *= 2;
            m *= Math.Pow(1.25 + perk[(int)Perk.Milestone], own / 25);
            if (Home && Array.IndexOf(Content.Eras[P.era].Home, b) >= 0) m *= 2;
            return m * PostPower(b);
        }

        double PostPower(int post)
        {
            if (!Home) return 1;
            int h = Array.IndexOf(P.posts, post);
            if (h < 0 || P.helpers[h] <= 0) return 1;
            double each = post == Content.Counter ? .1 : .15;
            return 1 + each * P.helpers[h] * (1 + perk[(int)Perk.Helper]) * (Content.Helpers[h].Favourite == post ? 2 : 1);
        }

        double BuffValley { get { double m = 1; foreach (Buff b in Buffs) m *= b.valley; return m; } }
        double BuffTouch { get { double m = 1; foreach (Buff b in Buffs) m *= b.touch; return m; } }

        public double RateOf(int building) { Refresh(); return rates[building] * BuffValley; }
        public double SteadyRate { get { Refresh(); double s = autoRate; foreach (double r in rates) s += r; return s; } }
        public double PerSecond => SteadyRate * BuffValley;
        public double SticksRate { get { Refresh(); return autoRate; } }
        public int ComboLimit => 50 + (int)PerkOf(Perk.Combo);
        public double ZoneLow => .6 - Math.Min(.35, PerkOf(Perk.Zone));
        public double ZoneHigh => Math.Min(.95, .82 + PerkOf(Perk.Zone) * .5);
        public bool Golden => Burning <= 0 && Heat >= ZoneLow && Heat <= ZoneHigh || Now == Happening.Heatwave;
        public double TouchValue { get { Refresh(); return touchBase * (1 + .005 * Combo) * (Golden ? 2 : 1) * BuffTouch * (Burning > 0 ? .2 : 1) * (Rules.hot && !Golden ? 0 : 1); } }
        public double PlainTouch { get { Refresh(); return touchBase; } }
        public double Discount => 1 - Math.Min(.6, PerkOf(Perk.Cheap));
        public double OfflineHours => 8 + PerkOf(Perk.Offline);
        public int MenuSlots => 2 + (int)PerkOf(Perk.Slot);

        // ---- time -------------------------------------------------------------

        public void Tick(double dt)
        {
            if (Finished) return;
            while (dt > 0) { double s = Math.Min(dt, .25); Step(s); dt -= s; }
        }

        void Step(double dt)
        {
            R.seconds += dt;
            if (Home) { P.seconds += dt; P.stats[(int)Stat.Minutes] = P.seconds / 60; }
            Earn(PerSecond * dt);

            if (Burning > 0) { Burning -= dt; Heat = Math.Max(0, Heat - heatCool * 1.5 * dt); }
            else Heat = Math.Max(0, Heat - heatCool * dt);
            if (Now == Happening.Heatwave) { Burning = 0; Heat = (ZoneLow + ZoneHigh) / 2; }
            if (Combo > 0 && (comboLeft -= dt) <= 0) Combo = 0;
            for (int i = Buffs.Count - 1; i >= 0; i--) if ((Buffs[i].left -= dt) <= 0) Buffs.RemoveAt(i);

            StepOrders(dt);
            StepGolden(dt);
            StepHappening(dt);
            if (Home) Watch();
            else if (!Finished && R.laid >= Goal) Finish();
        }

        void Earn(double v)
        {
            if (!(v > 0)) return;
            R.eggs += v; R.laid += v;
            if (!Home) return;
            P.laid += v; P.stats[(int)Stat.Laid] = P.laid;
        }

        void Add(Stat s, double v = 1) { if (Home) P.stats[(int)s] += v; }
        void Top(Stat s, double v) { if (Home && P.stats[(int)s] < v) P.stats[(int)s] = v; }

        public double AddBerries(double v)
        {
            if (!Home) return 0;
            v = Math.Max(1, Math.Round(v * (1 + perk[(int)Perk.Berries])));
            P.berries += v; P.berryTotal += v; P.stats[(int)Stat.Berries] = P.berryTotal;
            return v;
        }

        public double Away(double seconds)
        {
            seconds = Math.Max(0, Math.Min(seconds, OfflineHours * 3600));
            double v = SteadyRate * seconds;
            Earn(v);
            return v;
        }

        // ---- tapping --------------------------------------------------------

        public Tap Touch(bool held = false)
        {
            if (Finished) return default;
            Combo = Math.Min(ComboLimit, Combo + 1);
            comboLeft = comboHold;
            bool golden = Golden, burnt = Burning > 0;
            double v = TouchValue;
            bool lucky = Rng.Value() < .01 + PerkOf(Perk.Crit), echo = Rng.Value() < PerkOf(Perk.Echo);
            if (lucky) v *= 10;
            if (echo) v *= 2;
            Earn(v);
            Add(Stat.Clicks); Top(Stat.BestCombo, Combo);
            if (golden) Add(Stat.Perfect);
            if (lucky) Add(Stat.Crits);
            if (!burnt && Now != Happening.Heatwave)
            {
                Heat += held ? heatStep * .8 : heatStep;
                if (Heat >= 1) { Heat = 1; Burning = burnTime; Combo = 0; Add(Stat.Burnt); Notes.Enqueue(new Note(NoteKind.Burnt, 0, 0, "Too hot!")); }
            }
            return new Tap(v, lucky, golden, burnt, echo);
        }

        // ---- shopping ---------------------------------------------------------

        bool Pay(double cost)
        {
            if (!(R.eggs >= cost)) return false;
            R.eggs -= cost;
            dirty = true;
            return true;
        }

        public double ClickCost(int n = 1) => Economy.Price(15, 1.5, R.click, n, Discount);
        public double AutoCost(int n = 1) => Economy.Price(100, 1.5, R.auto, n, Discount);
        public double ValueCost => Economy.Price(1000 * Math.Pow(1.5, R.value * (R.value - 1) / 2.0), 60, R.value, 1, Discount);
        public bool BuyClick(int n = 1) { if (n < 1 || !Pay(ClickCost(n))) return false; R.click += n; return true; }
        public bool BuyAuto(int n = 1) { if (n < 1 || !Pay(AutoCost(n))) return false; R.auto += n; return true; }
        public bool BuyValue() { if (!Pay(ValueCost)) return false; R.value++; return true; }

        public bool Allowed(int b) => !Rules.noSpecies && b >= Rules.banned;
        public int Room(int b) => !Allowed(b) ? 0 : Rules.maxOwned > 0 ? Math.Max(0, Rules.maxOwned - R.own[b]) : 9999 - R.own[b];
        public double SpeciesCost(int b, int n = 1) => Economy.Price(Content.Species[b].Cost, Rules.growth, R.own[b], n, Discount);
        public int MaxBuy(int b) => Math.Min(Room(b), Economy.Affordable(R.eggs, Content.Species[b].Cost, Rules.growth, R.own[b], Discount));
        public bool Visible(int b) => Allowed(b) && (R.own[b] > 0 || b <= Rules.banned || R.own[b - 1] > 0 || R.laid >= Content.Species[b].Cost * .3);

        public bool Buy(int b, int n = 1)
        {
            if (n < 1 || n > Room(b) || !Pay(SpeciesCost(b, n))) return false;
            R.own[b] += n;
            int total = 0, kinds = 0;
            foreach (int o in R.own) { total += o; if (o > 0) kinds++; }
            Top(Stat.Species, total); Top(Stat.Kinds, kinds); Top(Stat.MaxOwned, R.own[b]);
            return true;
        }

        public double GainOf(int b)
        {
            Refresh();
            return RateFor(b, R.own[b] + 1) - rates[b];
        }

        public bool UpgradeOpen(int i)
        {
            if (R.upgrades[i]) return false;
            UpgradeDef u = Content.Upgrades[i];
            switch (u.Kind)
            {
                case UpgradeKind.Species: return Allowed(u.Target) && R.own[u.Target] >= u.Need;
                case UpgradeKind.Auto: return R.auto >= u.Need;
                default: return R.laid >= u.Cost * .2;
            }
        }

        public double UpgradeCost(int i) => Math.Ceiling(Content.Upgrades[i].Cost * Discount);

        public bool BuyUpgrade(int i)
        {
            if (!UpgradeOpen(i) || !Pay(UpgradeCost(i))) return false;
            R.upgrades[i] = true;
            Top(Stat.Upgrades, Count(R.upgrades));
            return true;
        }

        // ---- helpers and recipes ------------------------------------------------

        public bool HelperKnown(int i) => P.helpers[i] > 0 || i == 0 || R.own[Content.Helpers[i].Favourite] > 0;
        public double HelperCost(int i) => P.helpers[i] == 0 ? Content.Helpers[i].Hire : Math.Ceiling(3 * Math.Pow(P.helpers[i], 1.5) * (1 + .25 * i));

        public bool Train(int i)
        {
            double c = HelperCost(i);
            if (!Home || !HelperKnown(i) || P.helpers[i] >= HelperMax || P.berries < c) return false;
            P.berries -= c;
            if (P.helpers[i]++ == 0) Post(i, Array.IndexOf(P.posts, Content.Helpers[i].Favourite) < 0 ? Content.Helpers[i].Favourite : -1);
            P.stats[(int)Stat.Helpers] = Count(P.helpers);
            Top(Stat.HelperLevel, P.helpers[i]);
            dirty = true;
            return true;
        }

        public void Post(int helper, int post)
        {
            if (P.helpers[helper] == 0) return;
            if (post >= 0) { int old = Array.IndexOf(P.posts, post); if (old >= 0) P.posts[old] = -1; }
            P.posts[helper] = post;
            dirty = true;
        }

        public static double RecipePower(int i, int level) => level <= 0 ? 0 : Content.Recipes[i].Power * (1 + .5 * (level - 1));
        public double RecipeCost(int i) => P.recipes[i] == 0 ? Content.Recipes[i].Cost : Math.Ceiling((6 + Content.Recipes[i].Cost) * .8 * P.recipes[i]);
        public bool RecipeKnown(int i) => i == 0 || P.recipes[i] > 0 || P.recipes[i - 1] > 0;

        public bool Learn(int i)
        {
            double c = RecipeCost(i);
            if (!Home || !RecipeKnown(i) || P.recipes[i] >= RecipeMax || P.berries < c) return false;
            P.berries -= c; P.recipes[i]++;
            P.stats[(int)Stat.Recipes] = Count(P.recipes);
            dirty = true;
            return true;
        }

        public bool Serve(int i)
        {
            if (P.menu.Remove(i)) { dirty = true; return true; }
            if (P.recipes[i] == 0 || P.menu.Count >= MenuSlots) return false;
            P.menu.Add(i); dirty = true;
            return true;
        }

        // ---- orders -------------------------------------------------------------

        void StepOrders(double dt)
        {
            for (int i = Orders.Count - 1; i >= 0; i--)
                if ((Orders[i].left -= dt) <= 0)
                {
                    Notes.Enqueue(new Note(NoteKind.GuestLeft, Orders[i].guest, 0, Content.Guests[Orders[i].guest].Name + " left."));
                    Orders.RemoveAt(i); Add(Stat.Missed);
                }
            if (Orders.Count >= OrderSlots || R.laid < 150 || (orderIn -= dt) > 0) return;
            orderIn = Now == Happening.Rainbow ? 6 : Rules.orders > 1 ? 7 : Rng.Range(16, 34);
            Orders.Add(MakeOrder());
        }

        Order MakeOrder()
        {
            // nobody queues twice at once: there are always more guests than places
            int Weight(int g) { foreach (Order o in Orders) if (o.guest == g) return 0; return Content.Guests[g].Weight; }
            int sum = 0;
            for (int g = 0; g < Content.Guests.Length; g++) sum += Weight(g);
            int pick = Rng.Pick(sum), who = 0;
            while (pick >= Weight(who)) pick -= Weight(who++);
            GuestDef d = Content.Guests[who];
            var made = new Order { guest = who, line = Rng.Pick(d.Lines.Length), recipe = 0 };
            int level = 1;
            if (Home)
            {
                int known = Count(P.recipes), n = Rng.Pick(known);
                for (int i = 0; i < P.recipes.Length; i++) if (P.recipes[i] > 0 && n-- == 0) { made.recipe = i; level = P.recipes[i]; }
                if (!P.guests[who]) P.guests[who] = true;
            }
            made.need = Math.Ceiling(Math.Max(25, SteadyRate * Rng.Range(12, 32) + PlainTouch * 12));
            made.pay = Math.Ceiling(made.need * (1 + (.7 + .1 * level) * d.Pay * (1 + PerkOf(Perk.Order)) * PostPower(Content.Counter) * Rules.orders));
            made.berries = d.Berries + made.recipe / 6;
            made.patience = made.left = 75 * d.Patience * (1 + PerkOf(Perk.Patience));
            Notes.Enqueue(new Note(NoteKind.Guest, who, 0, d.Lines[made.line]));
            return made;
        }

        public bool Deliver(int i)
        {
            if (i < 0 || i >= Orders.Count || Finished) return false;
            Order o = Orders[i];
            if (R.eggs < o.need) return false;
            Earn(o.pay - o.need);
            Orders.RemoveAt(i);
            double s = AddBerries(o.berries * (Now == Happening.Rainbow ? 2 : 1));
            Add(Stat.Orders);
            Notes.Enqueue(new Note(NoteKind.Served, o.guest, s, null));
            TrySticker(.05);
            return true;
        }

        // ---- surprises ------------------------------------------------------------

        void StepGolden(double dt)
        {
            if (GoldenLeft > 0)
            {
                if ((GoldenLeft -= dt) <= 0) Notes.Enqueue(new Note(NoteKind.GoldenGone, 0, 0, null));
                return;
            }
            if (R.laid < 500 || (goldenIn -= dt * (1 + PerkOf(Perk.Golden))) > 0) return;
            goldenIn = Rng.Range(95, 200);
            GoldenLeft = 13;
            Notes.Enqueue(new Note(NoteKind.Golden, 0, 0, null));
        }

        public string CatchGolden()
        {
            if (GoldenLeft <= 0) return null;
            GoldenLeft = 0;
            Add(Stat.Golden);
            TrySticker(.2);
            double k = 1 + PerkOf(Perk.Frenzy);
            switch (Rng.Pick(Home ? 10 : 8))
            {
                case 0: case 1: case 2: return Boost("Frenzy", 7, 1, 35 * k, "Frenzy! The valley lays x7");
                case 3: case 4: return Boost("Busy Hands", 1, 20, 12 * k, "Busy hands! Taps x20");
                case 5: return Boost("Second Helping", 3, 3, 50 * k, "Second helping! Everything x3");
                case 6: case 7:
                    double v = Math.Max(50, Math.Min(R.eggs * .15, SteadyRate * 900) + SteadyRate * 60);
                    Earn(v);
                    return $"Windfall! +{Numbers.Format(v)}";
                default: return $"Berry basket! +{AddBerries(4 + Rng.Pick(5))} berries";
            }
        }

        string Boost(string name, double valleyK, double touchK, double seconds, string text)
        {
            Buffs.RemoveAll(b => b.name == name);
            Buffs.Add(new Buff { name = name, valley = valleyK, touch = touchK, left = seconds, total = seconds });
            Notes.Enqueue(new Note(NoteKind.Buff, 0, seconds, name));
            return text;
        }

        void StepHappening(double dt)
        {
            if (Now != Happening.None)
            {
                HappeningLeft -= dt;
                if (Now == Happening.Thieves && (snatchIn -= dt) <= 0)
                {
                    snatchIn = 2.2;
                    double bite = R.eggs * .006;
                    R.eggs -= bite; Stolen += bite;
                }
                if (HappeningLeft <= 0) End(Now == Happening.BerryRain || Now == Happening.Heatwave || Now == Happening.Rainbow || Now == Happening.BerryWind);
                return;
            }
            if (Rules.thieves) { if (R.laid > 1000 && (happeningIn -= dt * 9) <= 0) Begin(Happening.Thieves); return; }
            if (R.laid < 3000 || (happeningIn -= dt) > 0) return;
            int sum = 0;
            foreach (HappeningDef d in Content.Happenings) sum += d.Weight;
            int pick = Rng.Pick(sum), i = 0;
            while (pick >= Content.Happenings[i].Weight) pick -= Content.Happenings[i++].Weight;
            Begin(Content.Happenings[i].Id);
        }

        public void Begin(Happening h)
        {
            HappeningDef d = Content.Happenings[(int)h - 1];
            Now = h; HappeningLeft = HappeningTotal = d.Seconds; Hits = 0; HitsNeeded = d.Need; Stolen = 0; Caught = 0; snatchIn = 2.2;
            happeningIn = Rng.Range(130, 260);
            Offer = h == Happening.Tortoise ? Math.Ceiling(Math.Max(100, R.eggs * .05)) : h == Happening.BigOrder ? Math.Ceiling(Math.Max(500, SteadyRate * 100)) : 0;
            if (h == Happening.BerryRain) Boost(d.Name, 2, 1, d.Seconds, null);
            if (h == Happening.Rockslide) Boost(d.Name, .5, 1, d.Seconds, null);
            if (Home) P.seen[(int)h] = true;
            Notes.Enqueue(new Note(NoteKind.Happening, (int)h, 0, d.Name));
        }

        public bool Hit()
        {
            if (HitsNeeded == 0 || Now == Happening.None) return false;
            if (Now == Happening.BigOrder)
            {
                if (R.eggs < Offer) return false;
                Hits = 1; End(true);
                return true;
            }
            Hits++;
            if (Now == Happening.Thieves) Add(Stat.Thieves);
            if (Hits >= HitsNeeded) End(true);
            return true;
        }

        public double Catch()
        {
            if (Now == Happening.BerryRain) { Caught++; double v = SteadyRate * 2.5 + PlainTouch * 3; Earn(v); return v; }
            if (Now == Happening.BerryWind && Caught < 12) { Caught++; return AddBerries(1); }
            return 0;
        }

        public string Accept()
        {
            if (Now != Happening.Tortoise || R.eggs < Offer) return null;
            R.eggs -= Offer;
            double paid = Offer;
            int roll = Rng.Pick(20);
            End(true);
            if (roll < 11) { double back = paid + Math.Max(paid * 2, SteadyRate * 120); Earn(back - paid); R.eggs += paid; return $"A fair trade. +{Numbers.Format(back - paid)}"; }
            if (roll < 17) return Home ? $"A century of berries. +{AddBerries(8)}" : Boost("Frenzy", 7, 1, 25, "The hat hums. Home x7");
            return "A pebble. It seemed very proud of it.";
        }

        public void Decline() { if (Now == Happening.Tortoise) End(false); }

        void End(bool won)
        {
            Happening h = Now;
            Now = Happening.None;
            double gain = 0;
            if (won) switch (h)
                {
                    case Happening.Thieves: R.eggs += Stolen; gain = SteadyRate * 25 + PlainTouch * 15; break;
                    case Happening.Geyser: gain = SteadyRate * 150 + PlainTouch * 30; break;
                    case Happening.Hatchling: gain = SteadyRate * 90 + PlainTouch * 20; TrySticker(.3); break;
                    case Happening.BigOrder: gain = Offer * 1.5; AddBerries(15); break;
                    case Happening.Rockslide:
                        Buffs.RemoveAll(b => b.name == Content.Happenings[(int)h - 1].Name);
                        Boost("Fresh Rockslide", 2, 1, 30, null);
                        break;
                }
            Earn(gain);
            if (won) { Add(Stat.Events); TrySticker(.12); }
            Notes.Enqueue(new Note(won ? NoteKind.HappeningWon : NoteKind.HappeningLost, (int)h, won ? gain : h == Happening.Thieves ? Stolen : 0, null));
        }

        void TrySticker(double chance)
        {
            if (!Home || Rng.Value() >= chance * (1 + PerkOf(Perk.Sticker))) return;
            var missing = new List<int>();
            for (int i = 0; i < 6; i++) if (!P.stickers[P.era * 6 + i]) missing.Add(P.era * 6 + i);
            if (missing.Count == 0) return;
            int id = missing[Rng.Pick(missing.Count)];
            P.stickers[id] = true; P.stats[(int)Stat.Stickers] = Count(P.stickers); dirty = true;
            Notes.Enqueue(new Note(NoteKind.Sticker, id, 0, Content.Stickers[id]));
        }

        public void Pat() => Add(Stat.Pats);

        // ---- progress ---------------------------------------------------------------

        public int ErasOpen { get { int n = 0; foreach (EraDef w in Content.Eras) if (P.laid >= w.Unlock) n++; return n; } }

        public bool Travel(int w)
        {
            if (w < 0 || w >= ErasOpen) return false;
            P.era = w; dirty = true;
            return true;
        }

        void Watch()
        {
            int open = ErasOpen;
            if (open > (int)P.stats[(int)Stat.Eras])
            {
                if (P.stats[(int)Stat.Eras] >= 1) Notes.Enqueue(new Note(NoteKind.Era, open - 1, 0, Content.Eras[open - 1].Name));
                P.stats[(int)Stat.Eras] = open;
            }
            double rate = SteadyRate;
            if (rate > P.bestRate) { P.bestRate = rate; P.stats[(int)Stat.PerSecond] = rate; }
            for (int i = 0; i < Content.Feats.Length; i++)
            {
                if (P.feats[i] || P.stats[(int)Content.Feats[i].Stat] < Content.Feats[i].Need) continue;
                P.feats[i] = true; dirty = true;
                Notes.Enqueue(new Note(NoteKind.Feat, i, 0, Content.Feats[i].Name));
            }
        }

        public double FossilBase => Home ? Math.Floor(Economy.FossilsFor(R.laid) * (1 + PerkOf(Perk.Fossils))) : 0;

        public double EggsForFossils(double fossils) => 1e9 * Math.Pow(Math.Ceiling(fossils / (1 + PerkOf(Perk.Fossils))), 1 / .22) * 1.000001;

        public int AmberSlots => 1 + (int)PerkOf(Perk.Amber);
        public double CraterSize(int i, double power) => (i == 0 ? 4.2 : 2.3) * (1 + PerkOf(Perk.Blast)) * (.7 + .3 * power);
        public const int Craters = 3, BonesNeeded = 5;

        public Impact Aim(IReadOnlyList<Spot> spots, double power)
        {
            var hit = new bool[Content.Species.Length];
            double all = 0, inside = 0;
            for (int s = 0; s < hit.Length; s++)
            {
                if (R.own[s] == 0) continue;
                double worth = (1 + .15 * s) * Math.Min(1, .4 + R.own[s] / 40.0);
                all += worth;
                for (int i = 0; i < spots.Count && i < Craters; i++)
                {
                    double dx = spots[i].X - Content.Species[s].X, dy = spots[i].Y - Content.Species[s].Y, r = CraterSize(i, power);
                    if (dx * dx + dy * dy <= r * r) { hit[s] = true; break; }
                }
                if (hit[s]) inside += worth;
            }
            double cover = all > 0 ? inside / all : 0;
            bool perfect = power >= .95;
            return new Impact(Math.Floor(FossilBase * (1 + .6 * cover + (perfect ? .1 : 0))), cover, perfect, hit);
        }

        public Spot[] BestAim(double power = 1)
        {
            var spots = new List<Spot>();
            for (int i = 0; i < Craters; i++)
            {
                Spot best = default; double top = -1;
                for (double x = -10; x <= 10; x += .5)
                    for (double y = -3; y <= 8; y += .5)
                    {
                        spots.Add(new Spot(x, y));
                        double c = Aim(spots, power).Cover;
                        spots.RemoveAt(i);
                        if (c > top + 1e-9) { top = c; best = new Spot(x, y); }
                    }
                spots.Add(best);
            }
            return spots.ToArray();
        }

        public Impact Strike(IReadOnlyList<Spot> spots, double power, IReadOnlyList<int> amber = null)
        {
            Impact hit = Aim(spots, Math.Max(0, Math.Min(1, power)));
            if (hit.Fossils < 1) return hit;
            P.fossils += hit.Fossils; P.fossilTotal += hit.Fossils; P.impacts++;
            for (int s = 0; s < hit.Hit.Length; s++) if (hit.Hit[s] && R.own[s] >= 25) P.bones[s] = Math.Min(BonesNeeded, P.bones[s] + 1);
            P.stats[(int)Stat.Impacts] = P.impacts; P.stats[(int)Stat.Fossils] = P.fossilTotal; P.stats[(int)Stat.Skeletons] = Skeletons;
            Top(Stat.BestAim, Math.Floor(hit.Cover * 100 + 1e-6));

            Run old = R;
            int slots = AmberSlots;
            R = new Run();
            if (((int)PerkOf(Perk.Start) & 1) != 0) R.eggs = 5000;
            for (int i = 0; amber != null && i < amber.Count && i < slots; i++)
            {
                int s = amber[i];
                if (s < 0 || s >= old.own.Length || old.own[s] == 0) continue;
                R.own[s] = Math.Min(25, (old.own[s] + 1) / 2);
                for (int t = 0; t < 3; t++) R.upgrades[s * 5 + t] = old.upgrades[s * 5 + t] && R.own[s] >= Content.Upgrades[s * 5 + t].Need;
            }
            Orders.Clear(); Buffs.Clear(); Now = Happening.None; GoldenLeft = 0; Heat = Burning = 0; Combo = 0; orderIn = 15; goldenIn = 60; happeningIn = 150;
            dirty = true;
            return hit;
        }

        public int Skeletons { get { int n = 0; foreach (int b in P.bones) if (b >= BonesNeeded) n++; return n; } }
        public static int Stage(int own) => own >= 50 ? 2 : own >= 10 ? 1 : 0;

        public bool CanSpend
        {
            get
            {
                for (int i = 0; i < Content.Knots.Length; i++) if (KnotOpen(i) && P.fossils >= Content.Knots[i].Cost) return true;
                return StrataOpen && P.fossils >= StrataCost;
            }
        }

        // once the record is full, fossils keep a use: each layer costs more and lifts everything
        public const int StrataMax = 200;
        public const double StrataPower = 1.25;
        public bool StrataOpen => Count(P.knots) == P.knots.Length && P.strata < StrataMax;
        public double StrataCost => Math.Ceiling(1500 * Math.Pow(1.35, P.strata));

        public bool Dig()
        {
            if (!StrataOpen || P.fossils < StrataCost) return false;
            P.fossils -= StrataCost; P.strata++; dirty = true;
            return true;
        }

        public bool KnotOpen(int i) => !P.knots[i] && (Content.Knots[i].Depth == 0 || P.knots[i - 1]);

        public bool Tie(int i)
        {
            if (!KnotOpen(i) || P.fossils < Content.Knots[i].Cost) return false;
            P.fossils -= Content.Knots[i].Cost; P.knots[i] = true;
            P.stats[(int)Stat.Knots] = Count(P.knots); dirty = true;
            return true;
        }

        void Finish()
        {
            Finished = true;
            Notes.Enqueue(new Note(NoteKind.Goal, Trial, R.seconds, null));
        }

        public static int Medal(int trial, double seconds) => seconds <= Content.Trials[trial].Par ? 3 : seconds <= Content.Trials[trial].Par * 1.6 ? 2 : 1;

        public int Claim(int day)
        {
            if (!Finished) return 0;
            if (Mode == Mode.Trial)
            {
                int m = Medal(Trial, R.seconds);
                P.trials[Trial] = Math.Max(P.trials[Trial], m);
                P.stats[(int)Stat.Trials] = Count(P.trials);
                double s = 0; foreach (int x in P.trials) s += x;
                P.stats[(int)Stat.Medals] = s;
                return m;
            }
            bool first = P.dailyDone != day;
            P.dailyBest = first ? (int)R.seconds : Math.Min(P.dailyBest, (int)R.seconds);
            if (!first) return 0;
            P.dailyDone = day; P.stats[(int)Stat.Dailies]++;
            P.berries += 30; P.berryTotal += 30;
            return 30;
        }

        public static int Count(bool[] a) { int n = 0; foreach (bool x in a) if (x) n++; return n; }
        public static int Count(int[] a) { int n = 0; foreach (int x in a) if (x > 0) n++; return n; }
    }
}
