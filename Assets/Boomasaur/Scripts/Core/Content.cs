using System.Collections.Generic;

namespace Boom.Core
{
    public enum Perk
    {
        All, Click, Auto, Order, Berries, Golden, Frenzy, Offline, Crit, Combo, Zone, Cheap, Helper, Slot, Start, Fossils, Patience, Echo, Milestone, Sticker, Amber, Blast
    }

    public readonly struct SpeciesDef
    {
        public readonly string Key, Name, Blurb;
        public readonly double Cost, Rate;
        public readonly string[] Upgrades;
        public readonly double X, Y;
        public SpeciesDef(string key, string name, double cost, double rate, double x, double y, string blurb, params string[] upgrades)
        {
            X = x; Y = y; Key = key; Name = name; Cost = cost; Rate = rate; Blurb = blurb; Upgrades = upgrades;
        }
    }

    public enum UpgradeKind { Species, Touch, Auto, All }

    public readonly struct UpgradeDef
    {
        public readonly string Name, Text;
        public readonly UpgradeKind Kind;
        public readonly int Target, Need;
        public readonly double Cost, Power;
        public UpgradeDef(string name, string text, UpgradeKind kind, int target, int need, double cost, double power)
        {
            Name = name; Text = text; Kind = kind; Target = target; Need = need; Cost = cost; Power = power;
        }
    }

    public readonly struct EraDef
    {
        public readonly string Key, Name, Rule;
        public readonly double Unlock, Power;
        public readonly Perk Perk;
        public readonly int[] Home;
        public EraDef(string key, string name, double unlock, Perk perk, double power, string rule, params int[] home)
        {
            Key = key; Name = name; Unlock = unlock; Perk = perk; Power = power; Rule = rule; Home = home;
        }
    }

    public readonly struct HelperDef
    {
        public readonly string Key, Name, Trait, Line;
        public readonly int Favourite, Hire;
        public readonly Perk Perk;
        public readonly double Power;
        public HelperDef(string key, string name, int favourite, int hire, Perk perk, double power, string trait, string line)
        {
            Key = key; Name = name; Favourite = favourite; Hire = hire; Perk = perk; Power = power; Trait = trait; Line = line;
        }
    }

    public readonly struct RecipeDef
    {
        public readonly string Key, Name, Text;
        public readonly int Cost;
        public readonly Perk Perk;
        public readonly double Power;
        public RecipeDef(string key, string name, int cost, Perk perk, double power, string text)
        {
            Key = key; Name = name; Cost = cost; Perk = perk; Power = power; Text = text;
        }
    }

    public readonly struct GuestDef
    {
        public readonly string Key, Name;
        public readonly double Pay, Patience;
        public readonly int Berries, Weight;
        public readonly string[] Lines;
        public GuestDef(string key, string name, int weight, double pay, double patience, int berries, params string[] lines)
        {
            Key = key; Name = name; Weight = weight; Pay = pay; Patience = patience; Berries = berries; Lines = lines;
        }
    }

    public readonly struct KnotDef
    {
        public readonly string Name, Text;
        public readonly int Branch, Depth, Cost;
        public readonly Perk Perk;
        public readonly double Power;
        public KnotDef(int branch, int depth, int cost, Perk perk, double power, string name, string text)
        {
            Branch = branch; Depth = depth; Cost = cost; Perk = perk; Power = power; Name = name; Text = text;
        }
    }

    public readonly struct TrialDef
    {
        public readonly string Name, Rule, Icon;
        public readonly double Goal;
        public readonly int Par;
        public readonly Rules Rules;
        public TrialDef(string name, string icon, double goal, int par, Rules rules, string rule)
        {
            Name = name; Icon = icon; Goal = goal; Par = par; Rules = rules; Rule = rule;
        }
    }

    public readonly struct FeatDef
    {
        public readonly string Name, Text;
        public readonly Stat Stat;
        public readonly double Need;
        public FeatDef(string name, Stat stat, double need, string text) { Name = name; Stat = stat; Need = need; Text = text; }
    }

    public enum Stat
    {
        Laid, Clicks, Golden, Orders, Missed, Events, Species, Upgrades, Kinds, Helpers, Recipes, Stickers, Impacts, Fossils, Eras, Trials, Medals, Dailies,
        BestCombo, Perfect, Burnt, Crits, Thieves, PerSecond, Knots, Minutes, Berries, HelperLevel, MaxOwned, Pats, Skeletons, BestAim
    }

    public enum Happening { None, BerryRain, Thieves, Tortoise, Geyser, Heatwave, Rockslide, Rainbow, BigOrder, BerryWind, Hatchling }

    public readonly struct HappeningDef
    {
        public readonly Happening Id;
        public readonly string Name, Text;
        public readonly double Seconds;
        public readonly int Need, Weight;
        public HappeningDef(Happening id, string name, double seconds, int need, int weight, string text)
        {
            Id = id; Name = name; Seconds = seconds; Need = need; Weight = weight; Text = text;
        }
    }

    public static class Content
    {
        public const int Touch = 15;
        public const int Counter = 16;

        public static readonly SpeciesDef[] Species =
        {
            new SpeciesDef("compy", "Compsognathus", 500, 3, -3.3, -2.3, "Small. Fast. Already behind you.", "Quicker Feet", "Snack Pouch", "Pack Of Five", "Tiny Roar", "Not Small, Concentrated"),
            new SpeciesDef("proto", "Protoceratops", 5e3, 20, 3.5, -2.4, "Looks like a big one. Is not a big one.", "Sheep Lessons", "Beak Polish", "Longer Naps", "Family Discount", "Officially Medium"),
            new SpeciesDef("pachy", "Pachycephalosaurus", 6e4, 150, -5.7, -0.7, "Says hello with its head. So does its cousin.", "Thicker Skull", "Even Thicker Skull", "Polite Headbutt", "Helmet Hair", "The Unbreakable Nod"),
            new SpeciesDef("dimetro", "Dimetrodon", 7e5, 1000, 5.9, -0.8, "Not a dinosaur. Please do not tell it.", "Sail Oil", "Morning Sun", "Sideways Parking", "Solar Eggs", "Honorary Dinosaur"),
            new SpeciesDef("para", "Parasaurolophus", 8e6, 7000, -3.9, 1.7, "Plays one note. Plays it well.", "Second Note", "Breathing Lessons", "Swamp Acoustics", "Brass Section", "The Long Solo"),
            new SpeciesDef("raptor", "Velociraptor", 1.5e8, 4e4, 3.7, 1.5, "Opens doors. Soon, locks.", "Feather Care", "Clever Girls", "Door Practice", "Synchronised Staring", "Has A Key"),
            new SpeciesDef("stego", "Stegosaurus", 3e9, 2.3e5, -7.7, 2.1, "A brain like a walnut. A heart like a barn.", "Plate Polish", "Two Thoughts", "Tail Etiquette", "Warm Plates", "Third Thought"),
            new SpeciesDef("anky", "Ankylosaurus", 6e10, 1.35e6, 7.9, 1.9, "Owns a door knocker. Is a door knocker.", "Shinier Bumps", "Club Night", "Low Gravity Nap", "Armour For The Armour", "Cannot Be Tipped"),
            new SpeciesDef("trike", "Triceratops", 1.2e12, 8e6, -5.7, 4.4, "Three horns, no patience.", "Horn Wax", "Bigger Frill", "Garden Rights", "Right Of Way", "Four Horns, Emotionally"),
            new SpeciesDef("ptera", "Pteranodon", 2.4e13, 4.7e7, 0, 3.4, "Also not a dinosaur. Has made its peace with it.", "Lighter Lunch", "Thermal Map", "Fish Radar", "Soft Landings", "Never Lands"),
            new SpeciesDef("theri", "Therizinosaurus", 5e14, 2.8e8, 5.9, 4.5, "Those are for salad. Honestly.", "Nail File", "Longer Salad", "Back Scratcher", "Feather Coat", "Peaceful, Mostly"),
            new SpeciesDef("spino", "Spinosaurus", 1e16, 1.65e9, 9.4, 5.0, "Swims. Tells everyone it swims.", "Better Paddles", "River Permit", "Sail Trim", "Deep End", "Mentioned It Again"),
            new SpeciesDef("brachio", "Brachiosaurus", 2e17, 9.5e9, -1.7, 6.4, "The weather is different up there.", "Neck Warmers", "Treetop Buffet", "Thunder Steps", "Reserved Horizon", "Above The Clouds"),
            new SpeciesDef("carno", "Carnotaurus", 4e18, 5.6e10, 2.6, 6.1, "Terrible arms. Do not mention it.", "Horn Shine", "Sprint Finish", "Sleeves", "Longer Sleeves", "Nobody Laughed"),
            new SpeciesDef("rex", "Tyrannosaurus", 8e19, 3.3e11, -9.2, 5.6, "The king. The king would like a snack.", "Louder Roar", "Reach Extender", "Royal Nap", "Fear Itself", "Long Live The King")
        };

        static readonly double[] tierCost = { 20, 200, 3000, 4e5, 5e8 };
        static readonly int[] tierNeed = { 1, 10, 25, 50, 100 };
        public static readonly UpgradeDef[] Upgrades = MakeUpgrades();

        static UpgradeDef[] MakeUpgrades()
        {
            var list = new List<UpgradeDef>();
            for (int b = 0; b < Species.Length; b++)
                for (int t = 0; t < 5; t++)
                    list.Add(new UpgradeDef(Species[b].Upgrades[t], $"{Species[b].Name} lays twice as many eggs.", UpgradeKind.Species, b, tierNeed[t], Species[b].Cost * tierCost[t], 2));

            string[] touch = { "Knuckle Tap", "Stone Hammer", "Warm Hands", "Two-Fisted Tap", "Listening Ear", "Better Stone", "Drum Practice", "Thumb Of Legend", "Helping Claws", "The Perfect Tap" };
            for (int i = 0; i < 10; i++)
                list.Add(new UpgradeDef(touch[i], "Each tap adds 1% of a second.", UpgradeKind.Touch, 0, 0, 2e4 * System.Math.Pow(55, i), .01));

            string[] auto = { "Sharper Beaks", "Woodpecker Rota", "Hollow Log", "Synchronised Pecking", "Birds With A Plan" };
            for (int i = 0; i < 5; i++)
                list.Add(new UpgradeDef(auto[i], "Pecking birds work three times as hard.", UpgradeKind.Auto, 0, 10 + i * 15, 5e4 * System.Math.Pow(900, i), 3));

            string[] all = { "Fresh Water", "Shade Trees", "Lunch Together", "Cave Newspaper", "Big Drum", "Founders' Day", "Free Naps", "Valley Parade", "Everyone's Hatchday", "One Big Herd" };
            for (int i = 0; i < 10; i++)
                list.Add(new UpgradeDef(all[i], "The whole valley lays 25% more.", UpgradeKind.All, 0, 0, 5e6 * System.Math.Pow(120, i), 1.25));
            return list.ToArray();
        }

        public static readonly EraDef[] Eras =
        {
            new EraDef("triassic", "Triassic Sands", 0, Perk.Click, .5, "Taps are worth 50% more.", 0, 2, 3),
            new EraDef("jurassic", "Jurassic Grove", 5e6, Perk.Zone, .08, "The warm zone is wider.", 4, 6, 12),
            new EraDef("coast", "Cretaceous Coast", 3e9, Perk.Order, .5, "Guests pay 50% more.", 9, 11),
            new EraDef("volcano", "Smoking Hills", 2e12, Perk.Cheap, .08, "Everything costs 8% less.", 5, 13),
            new EraDef("ice", "First Snow", 2e15, Perk.Golden, .5, "Golden eggs come by 50% more often.", 1, 7),
            new EraDef("crater", "After The Boom", 5e18, Perk.All, .5, "The whole valley lays 50% more.", 8, 10, 14)
        };

        public static readonly HelperDef[] Helpers =
        {
            new HelperDef("dodo", "Pim", 0, 0, Perk.Click, .1, "Taps +10% a level", "I am extremely hard to get rid of."),
            new HelperDef("frog", "Lily", 3, 6, Perk.Zone, .01, "Wider warm zone", "I have been boiled before. You notice too late."),
            new HelperDef("beaver", "Chip", 2, 14, Perk.Cheap, .01, "Prices -1% a level", "It is not a dam. It is a feature."),
            new HelperDef("turtle", "Nana Shell", 6, 25, Perk.Order, .08, "Guests +8% a level", "I remember when this was all ocean."),
            new HelperDef("shrew", "Dot", 1, 40, Perk.Berries, .06, "Berries +6% a level", "One day all this will be ours. No rush."),
            new HelperDef("glypto", "Boulder", 7, 60, Perk.Milestone, .02, "Herd bonus +2% a level", "People sit on me. I allow it."),
            new HelperDef("newt", "Axel", 4, 90, Perk.Combo, 5, "Longer combos", "I grew this leg back this morning."),
            new HelperDef("mammoth", "Woolly", 12, 130, Perk.Offline, .5, "30 more minutes offline a level", "I never forget. I am always tired."),
            new HelperDef("terror", "Madame Beak", 9, 180, Perk.Golden, .05, "More golden eggs", "Birds are dinosaurs, darling. Look it up."),
            new HelperDef("saber", "Fang", 5, 250, Perk.Crit, .004, "Luckier taps", "I bit my own lip in 40,000 BC. Still hurts."),
            new HelperDef("elk", "Baron Antler", 8, 340, Perk.Auto, .25, "Pecking birds +25% a level", "Doors were a mistake."),
            new HelperDef("sloth", "Mo", 14, 480, Perk.All, .04, "The whole valley +4% a level", "I started this sentence last week.")
        };

        public static readonly RecipeDef[] Recipes =
        {
            new RecipeDef("fern", "Fern Salad", 0, Perk.All, .15, "Valley +{0}%"),
            new RecipeDef("mash", "Root Mash", 4, Perk.Click, .4, "Taps +{0}%"),
            new RecipeDef("soup", "Warm Mud Soup", 8, Perk.Zone, .025, "Warm zone +{0}%"),
            new RecipeDef("skewer", "Berry Skewer", 12, Perk.Order, .2, "Guests +{0}%"),
            new RecipeDef("wrap", "Leaf Wrap", 18, Perk.All, .22, "Valley +{0}%"),
            new RecipeDef("seed", "Seed Crunch", 25, Perk.Auto, .6, "Pecking birds +{0}%"),
            new RecipeDef("juice", "Loud Juice", 34, Perk.Combo, 15, "Combo limit +{0}"),
            new RecipeDef("cone", "Pine Cone Pie", 45, Perk.Golden, .15, "Golden eggs +{0}%"),
            new RecipeDef("jam", "Red Jam", 58, Perk.Berries, .2, "Berries +{0}%"),
            new RecipeDef("stew", "Slow Stew", 74, Perk.Offline, 1, "Offline +{0} h"),
            new RecipeDef("fish", "Flat Fish", 92, Perk.All, .35, "Valley +{0}%"),
            new RecipeDef("ice", "Shaved Glacier", 115, Perk.Cheap, .025, "Prices -{0}%"),
            new RecipeDef("honey", "Wild Honey", 140, Perk.Frenzy, .2, "Frenzies last +{0}%"),
            new RecipeDef("clover", "Lucky Clover Bowl", 170, Perk.Crit, .01, "Lucky tap +{0}%"),
            new RecipeDef("shroom", "Cave Mushroom", 205, Perk.Helper, .2, "Helpers +{0}%"),
            new RecipeDef("melon", "Echo Melon", 245, Perk.Echo, .06, "Repeat tap +{0}%"),
            new RecipeDef("tea", "Patience Tea", 290, Perk.Patience, .3, "Guests wait +{0}%"),
            new RecipeDef("egg", "Ostrich Omelette", 340, Perk.Milestone, .06, "Herd bonus +{0}%"),
            new RecipeDef("feast", "Herd Feast", 400, Perk.All, .6, "Valley +{0}%"),
            new RecipeDef("amber", "Amber Glaze", 500, Perk.Fossils, .1, "Fossils +{0}%")
        };

        public static readonly GuestDef[] Guests =
        {
            new GuestDef("compy", "Zip", 10, 1.3, 0.8, 1, "Quickly. I am late for being early.", "I will pay well. I will not stand still."),
            new GuestDef("proto", "Bea", 10, 1, 1.2, 1, "One for me. One for the rock I named.", "Is it organic? What is organic?"),
            new GuestDef("para", "Honk", 10, 0.9, 1.4, 2, "HOOONK. That means please.", "I would sing for it. I will sing anyway."),
            new GuestDef("trike", "Tripp", 10, 0.8, 1.1, 3, "My mum says I may have three. One per horn.", "I saved up all my berries!"),
            new GuestDef("ptera", "Skye", 6, 1.5, 1, 2, "To fly away with, thanks.", "Do you do window service?"),
            new GuestDef("stego", "Walter", 6, 1.2, 1.5, 2, "Hello. What was I doing? Hello.", "I had a thought. It has gone home."),
            new GuestDef("rex", "King Reginald", 3, 3, 0.9, 6, "One feeds the king. The king cannot reach.", "Bring it here. No, closer. Closer."),
            new GuestDef("raptor", "The Stranger", 2, 2, 0.7, 8, "You did not see me. You saw three of me.", "I will remember this door.")
        };

        public static readonly HappeningDef[] Happenings =
        {
            new HappeningDef(Happening.BerryRain, "Berry Rain", 25, 0, 10, "The valley lays double. Catch the berries!"),
            new HappeningDef(Happening.Thieves, "Egg Thieves", 22, 8, 10, "Compies are carrying off your eggs. Shoo!"),
            new HappeningDef(Happening.Tortoise, "A Tortoise's Offer", 30, 0, 6, "Pay a little. It has been carrying something for a century."),
            new HappeningDef(Happening.Geyser, "Stuck Geyser", 14, 12, 7, "Stamp on it until it blows!"),
            new HappeningDef(Happening.Heatwave, "Heatwave", 20, 0, 8, "The egg stays warm by itself. Go!"),
            new HappeningDef(Happening.Rockslide, "Rockslide", 25, 10, 7, "Half the valley is blocked. Break the rocks!"),
            new HappeningDef(Happening.Rainbow, "Rainbow Hour", 40, 0, 7, "Guests pay double berries."),
            new HappeningDef(Happening.BigOrder, "The Migration", 60, 1, 5, "A whole herd is passing through, and hungry."),
            new HappeningDef(Happening.BerryWind, "Berry Wind", 18, 0, 6, "Loose berries in the air. Catch them!"),
            new HappeningDef(Happening.Hatchling, "Runaway Hatchling", 20, 6, 8, "One of them learned to run before it learned to stop!")
        };

        public static readonly string[] Branches = { "Tapping", "Valley", "Friends", "Luck", "Deep Time" };
        public static readonly KnotDef[] Knots = MakeKnots();

        static KnotDef[] MakeKnots()
        {
            int[] cost = { 1, 3, 8, 22, 60, 170, 480, 1400 };
            var perks = new (Perk p, double v, string n, string t)[,]
            {
                { (Perk.Click, 1, "Steady Hand", "Taps +100%"), (Perk.Combo, 25, "Heartbeat", "Combo limit +25"), (Perk.Zone, .04, "Brooding", "Wider warm zone"), (Perk.Echo, .1, "Echo", "10% of taps repeat"),
                  (Perk.Click, 4, "Heavy Stone", "Taps +400%"), (Perk.Auto, 3, "Dawn Chorus", "Pecking birds +300%"), (Perk.Combo, 75, "Drum Solo", "Combo limit +75"), (Perk.Click, 20, "Hand Of Nature", "Taps +2000%") },
                { (Perk.All, .15, "Good Soil", "Valley +15%"), (Perk.Cheap, .05, "Migration Route", "Prices -5%"), (Perk.All, .25, "Better Soil", "Valley +25%"), (Perk.Milestone, .1, "Herd Instinct", "Herd bonus +10%"),
                  (Perk.All, .4, "Black Soil", "Valley +40%"), (Perk.Cheap, .07, "Old Shortcuts", "Prices -7%"), (Perk.All, .7, "Living Soil", "Valley +70%"), (Perk.All, 1.5, "First Garden", "Valley +150%") },
                { (Perk.Order, .5, "Good Manners", "Guests +50%"), (Perk.Helper, .25, "Shared Burrow", "Helpers +25%"), (Perk.Slot, 1, "Longer Menu", "One more dish on the menu"), (Perk.Patience, .5, "Shady Queue", "Guests wait 50% longer"),
                  (Perk.Berries, .5, "Berry Bushes", "Berries +50%"), (Perk.Helper, .75, "Bigger Burrow", "Helpers +75%"), (Perk.Slot, 1, "Full Menu", "One more dish on the menu"), (Perk.Helper, 2, "Family Tree", "Helpers +200%") },
                { (Perk.Golden, .25, "Shiny Nest", "Golden eggs +25%"), (Perk.Crit, .02, "Wishbone", "Lucky tap +2%"), (Perk.Frenzy, .5, "Second Wind", "Frenzies last 50% longer"), (Perk.Sticker, .5, "Good Eyes", "Keepsakes turn up 50% more"),
                  (Perk.Golden, .5, "Shinier Nest", "Golden eggs +50%"), (Perk.Crit, .03, "Second Wishbone", "Lucky tap +3%"), (Perk.Frenzy, 1, "Third Wind", "Frenzies last 100% longer"), (Perk.Golden, 1, "Golden Age", "Golden eggs +100%") },
                { (Perk.Start, 1, "Packed Lunch", "Start each age with 5,000 eggs"), (Perk.Blast, .15, "Bigger Boom", "Craters 15% wider"), (Perk.Amber, 1, "Second Drop", "One more species in amber"), (Perk.Fossils, .15, "Soft Brush", "Fossils +15%"),
                  (Perk.Offline, 8, "Hibernation", "Offline +8 h"), (Perk.Blast, .25, "Biggest Boom", "Craters 25% wider"), (Perk.Amber, 1, "Third Drop", "One more species in amber"), (Perk.Fossils, .75, "Bone Whisperer", "Fossils +75%") }
            };
            var list = new KnotDef[40];
            for (int b = 0; b < 5; b++)
                for (int d = 0; d < 8; d++)
                {
                    var (p, v, n, t) = perks[b, d];
                    list[b * 8 + d] = new KnotDef(b, d, cost[d], p, v, n, t);
                }
            return list;
        }

        public static readonly TrialDef[] Trials =
        {
            new TrialDef("Bare Claws", "i_tap", 1e6, 360, new Rules { noSpecies = true }, "No dinosaurs. Only your hands and the birds."),
            new TrialDef("Small Valley", "i_lock", 5e8, 1200, new Rules { maxOwned = 10 }, "Ten of each species, no more."),
            new TrialDef("Late Bloomers", "i_cross", 2e7, 900, new Rules { banned = 3 }, "No Compsognathus, Protoceratops or Pachycephalosaurus."),
            new TrialDef("Warm Or Nothing", "i_flame", 2e6, 420, new Rules { hot = true }, "Taps only count in the warm zone. The valley lays half."),
            new TrialDef("Hard Winter", "i_chart", 1e8, 750, new Rules { growth = 1.28 }, "Prices climb almost twice as fast."),
            new TrialDef("Watering Hole", "i_people", 1e8, 750, new Rules { orders = 4, valleyRate = .4 }, "The valley lays 40%. Guests pay four times more, and never stop."),
            new TrialDef("Thief Season", "i_bolt", 2e8, 680, new Rules { thieves = true }, "Compies. Again. And again."),
            new TrialDef("The Billion", "i_crown", 1e9, 1080, new Rules(), "No tricks. One billion eggs, against the clock.")
        };

        public static readonly FeatDef[] Feats =
        {
            new FeatDef("Hello, World", Stat.Laid, 1, "Collect an egg"),
            new FeatDef("Dozen Dozens", Stat.Laid, 1000, "Collect 1,000 eggs"),
            new FeatDef("Basket Case", Stat.Laid, 1e6, "Collect a million"),
            new FeatDef("Egg-onomy", Stat.Laid, 1e9, "Collect a billion"),
            new FeatDef("Do Not Trip", Stat.Laid, 1e12, "Collect a trillion"),
            new FeatDef("Shell Company", Stat.Laid, 1e15, "Collect a quadrillion"),
            new FeatDef("Milky Whey", Stat.Laid, 1e18, "Collect a quintillion"),
            new FeatDef("Before The Chicken", Stat.Laid, 1e21, "Collect a sextillion"),
            new FeatDef("Steady Trickle", Stat.PerSecond, 100, "100 eggs a second"),
            new FeatDef("Busy Valley", Stat.PerSecond, 1e6, "A million a second"),
            new FeatDef("Egg Weather", Stat.PerSecond, 1e12, "A trillion a second"),
            new FeatDef("Tap", Stat.Clicks, 1, "Tap the egg"),
            new FeatDef("Tap Tap", Stat.Clicks, 500, "Tap 500 times"),
            new FeatDef("Anybody Home", Stat.Clicks, 5000, "Tap 5,000 times"),
            new FeatDef("It Knows You Now", Stat.Clicks, 25000, "Tap 25,000 times"),
            new FeatDef("Pulse", Stat.BestCombo, 25, "Reach a combo of 25"),
            new FeatDef("Groove", Stat.BestCombo, 75, "Reach a combo of 75"),
            new FeatDef("Tribal Drums", Stat.BestCombo, 150, "Reach a combo of 150"),
            new FeatDef("Just Warm Enough", Stat.Perfect, 50, "Tap 50 times in the warm zone"),
            new FeatDef("Mother Hen", Stat.Perfect, 2000, "Tap 2,000 times in the warm zone"),
            new FeatDef("Hard Boiled", Stat.Burnt, 1, "Overheat the egg"),
            new FeatDef("Hot Head", Stat.Burnt, 25, "Overheat the egg 25 times"),
            new FeatDef("Lucky Claw", Stat.Crits, 100, "Land 100 lucky taps"),
            new FeatDef("Little Family", Stat.Species, 10, "Own 10 dinosaurs"),
            new FeatDef("Proper Herd", Stat.Species, 100, "Own 100 dinosaurs"),
            new FeatDef("Traffic Problem", Stat.Species, 500, "Own 500 dinosaurs"),
            new FeatDef("The Ground Shakes", Stat.Species, 1000, "Own 1,000 dinosaurs"),
            new FeatDef("Diversity", Stat.Kinds, 8, "Own 8 species"),
            new FeatDef("Full Ark, No Boat", Stat.Kinds, 15, "Own all 15 species"),
            new FeatDef("Favourite Child", Stat.MaxOwned, 100, "Own 100 of one species"),
            new FeatDef("Tinkerer", Stat.Upgrades, 10, "Buy 10 upgrades in one age"),
            new FeatDef("Evolved", Stat.Upgrades, 60, "Buy 60 upgrades in one age"),
            new FeatDef("Peak Dinosaur", Stat.Upgrades, 100, "Buy all 100 upgrades in one age"),
            new FeatDef("Table For One", Stat.Orders, 1, "Serve a guest"),
            new FeatDef("Regulars", Stat.Orders, 50, "Serve 50 guests"),
            new FeatDef("Watering Hole Of The Year", Stat.Orders, 300, "Serve 300 guests"),
            new FeatDef("Slow Service", Stat.Missed, 10, "Let 10 guests leave"),
            new FeatDef("Odd Company", Stat.Helpers, 3, "Befriend 3 helpers"),
            new FeatDef("Wrong Century, Right Crew", Stat.Helpers, 12, "Befriend all 12 helpers"),
            new FeatDef("Employee Of The Epoch", Stat.HelperLevel, 10, "Raise a helper to level 10"),
            new FeatDef("Forager", Stat.Recipes, 5, "Know 5 recipes"),
            new FeatDef("Cave Chef", Stat.Recipes, 20, "Know all 20 recipes"),
            new FeatDef("Something Shiny", Stat.Golden, 1, "Catch a golden egg"),
            new FeatDef("Gold Fever", Stat.Golden, 50, "Catch 50 golden eggs"),
            new FeatDef("Interesting Times", Stat.Events, 5, "Live through 5 surprises"),
            new FeatDef("Never A Dull Era", Stat.Events, 75, "Live through 75 surprises"),
            new FeatDef("Neighbourhood Watch", Stat.Thieves, 100, "Shoo 100 thieves"),
            new FeatDef("Boom", Stat.Impacts, 1, "End an age"),
            new FeatDef("Mass Extinction Enthusiast", Stat.Impacts, 10, "End 10 ages"),
            new FeatDef("Direct Hit", Stat.BestAim, 90, "Cover 90% of the valley in one strike"),
            new FeatDef("Old Bones", Stat.Fossils, 1000, "Dig up 1,000 fossils"),
            new FeatDef("First Exhibit", Stat.Skeletons, 1, "Rebuild an animal from bones"),
            new FeatDef("Night At The Museum", Stat.Skeletons, 15, "Rebuild all 15 animals"),
            new FeatDef("Deep Roots", Stat.Knots, 20, "Learn 20 fossil skills"),
            new FeatDef("Fossil Record", Stat.Knots, 40, "Learn all 40 skills"),
            new FeatDef("New Scenery", Stat.Eras, 2, "Reach the second era"),
            new FeatDef("After The Boom", Stat.Eras, 6, "Reach all six eras"),
            new FeatDef("Full Drawer", Stat.Stickers, 36, "Find all 36 keepsakes"),
            new FeatDef("Eight For Eight", Stat.Trials, 8, "Finish all 8 trials"),
            new FeatDef("Early Riser", Stat.Dailies, 5, "Finish 5 daily hatches")
        };

        public static readonly string[] Stickers =
        {
            "Hot Stone", "Snake Skin", "Desert Rose", "Dry Beetle", "First Footprint", "Sun-Bleached Horn",
            "Fern Print", "Giant Dragonfly", "Tree Sap", "Mossy Tooth", "Rain Pebble", "Lost Feather",
            "Spiral Shell", "Shark Tooth", "Sea Glass", "Message, No Bottle", "Very Old Crab", "Pearl",
            "Black Glass", "Warm Pebble", "Ash Rose", "Lava Drip", "Singed Leaf", "Sulphur Star",
            "Snowflake, Kept", "Frozen Berry", "Ice Mirror", "Left Mitten", "Woolly Tuft", "Cold Bell",
            "Star Iron", "Glass Tear", "Glowing Moss", "First Flower", "Tiny Mammal Hat", "One More Egg"
        };

        public static readonly string[][] Story =
        {
            new[] { "dodo|Oh good, hands. Mine are decorative. Tap that egg, would you?", "dodo|Every tap brings another one. Do not ask how. I stopped asking.", "dodo|Fill this valley and somebody big will come and say hello.", "dodo|There is a light up there, by the way. It was smaller yesterday." },
            new[] { "frog|Trees! Shade! Finally, somewhere to be damp.", "beaver|I give this place a good fifty million years.", "frog|And the light?", "beaver|I give this place a good fifty minutes." },
            new[] { "turtle|I hatched on this beach. It was further out then.", "rex|WHO IS IN CHARGE HERE.", "turtle|You are, dear.", "rex|GOOD. CARRY ON." },
            new[] { "saber|The ground is warm. The ground should not be warm.", "terror|The sky is warm too, darling. Everyone is looking up.", "saber|What happens when it lands?", "terror|We start again. With better hats." },
            new[] { "mammoth|You kept the eggs warm. All of them. I remember every one.", "shrew|I have been thinking. We are small. We could wait it out.", "mammoth|And then?", "shrew|And then it is our turn. But no rush." },
            new[] { "sloth|It... landed.", "dodo|It lands every time, Mo.", "sloth|And... something... always... comes up... after.", "dodo|There. Look. By your foot. An egg.", "dodo|Go on, then. You know what to do." }
        };
    }
}
