using System;
using System.Collections.Generic;
using Boom.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// Full-screen pages. One is open at a time; Back always returns to where you were.
public class Screens
{
    readonly RectTransform root;
    readonly Main main;
    RectTransform page;
    Component first;
    public bool Open => page;
    public Action OnBack;

    Game G => main.Town;
    Profile P => main.Town.P;

    public Screens(Main main)
    {
        this.main = main;
        root = Kit.Canvas("Screens", 10);
    }

    public void Close()
    {
        if (!page) return;
        UnityEngine.Object.Destroy(page.gameObject);
        page = null;
        OnBack = null;
        main.Valley.Blur = 0f;
        Sound.Play("close", 0.4f);
    }

    RectTransform Page(string title, string icon, float w = 1500f, float h = 930f, Action back = null, bool plain = false)
    {
        if (page) UnityEngine.Object.Destroy(page.gameObject);
        else Sound.Play("open", 0.4f);
        first = null;
        page = Kit.Fill(root, title);
        Kit.Shade(page, plain ? 0.35f : 0.62f);
        OnBack = back ?? Close;
        var p = Kit.Box(page, "panel", Kit.CC, 0f, 0f, w, h, true);
        p.gameObject.AddComponent<Enter>();
        main.Valley.Blur = 1f;
        if (icon != null) Kit.Icon(p.transform, icon, Kit.TL, 36f, -26f, 66f, icon.StartsWith("i_") ? Theme.Amber : null);
        Kit.Head(p.transform, title, 50, Kit.TL, icon != null ? 116f : 40f, -28f, Theme.Cream);
        var x = Kit.Button(p.transform, "round_dark", Kit.TR, -24f, -20f, 78f, 82f, () => OnBack(), null, 0, "i_cross");
        first = x;
        return p.rectTransform;
    }

    void Done(Component focus = null)
    {
        if (focus) first = focus;
        if (main.OnPad) Kit.Focus(first);
    }

    /// The first arrow or stick push on a page picks its main button, with nothing lit before.
    public void Reach(Keyboard keys, Gamepad pad)
    {
        var events = EventSystem.current;
        if (!events || !first || events.currentSelectedGameObject && events.currentSelectedGameObject.activeInHierarchy) return;
        bool arrow = keys != null && (keys.upArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame);
        bool stick = pad != null && (pad.leftStick.ReadValue().sqrMagnitude > 0.2f || pad.dpad.ReadValue().sqrMagnitude > 0f);
        if (arrow || stick) Kit.Focus(first);
    }

    // ---- title -------------------------------------------------------------------

    public void Title()
    {
        if (page) UnityEngine.Object.Destroy(page.gameObject);
        page = Kit.Fill(root, "Title");
        OnBack = null;
        main.Valley.Blur = 0f;
        var dark = Kit.Box(page, "glow", Kit.CL, -900f, 0f, 2100f, 2300f);
        dark.color = new Color(0.1f, 0.06f, 0.22f, 0.92f);
        var logo = Kit.Head(page, "Boomasaur", 168, Kit.TL, 110f, -80f, Theme.Amber, TextAnchor.UpperLeft, 1100f, true);
        logo.gameObject.AddComponent<Enter>().from = new Vector2(-60f, 0f);
        float y = -350f;
        Press top = null;
        void Item(string text, Action act, string sub = null)
        {
            if (sub != null)
            {
                top = Kit.Button(page, "btn_amber", Kit.TL, 96f, y, 540f, 142f, act);
                Kit.Head(top.transform, text, 52, Kit.TL, 34f, -20f, Theme.Dark);
                Kit.Label(top.transform, sub, 24, Kit.TL, 36f, -84f, Theme.Rust, TextAnchor.UpperLeft, 470f);
                y -= 172f;
                return;
            }
            var r = Kit.Rect(page, text, Kit.TL, 96f, y, 460f, 62f, typeof(Image), typeof(Button));
            r.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.001f);
            r.GetComponent<Button>().transition = Selectable.Transition.None;
            var p = r.gameObject.AddComponent<Press>();
            p.act = act;
            p.label = Kit.Head(r, text, 40, Kit.CL, 34f, 0f, Theme.Cream, TextAnchor.MiddleLeft, 420f, true);
            var mark = Kit.Icon(r, "i_play", Kit.CL, -8f, 0f, 30f, Theme.Amber);
            var glow = r.gameObject.AddComponent<Lit>();
            glow.text = p.label;
            glow.mark = mark;
            top ??= p;
            y -= 66f;
        }
        if (Save.Exists)
        {
            int n = 0;
            foreach (int o in G.R.own) n += o;
            Item("Continue", main.Begin, Loc.F(n == 1 ? "{0}. {1} dinosaur, {2} eggs" : "{0}. {1} dinosaurs, {2} eggs", Content.Eras[P.era].Name, n, Options.N(G.R.eggs)));
            Item("New Valley", () => Confirm("Start over?", "Your valley, fossils and museum will be gone for good.", "Erase everything", () => { Save.Erase(); main.Fresh(); }, Title));
        }
        else Item("Start", main.Begin, "One egg. How hard can it be?");
        Item("Trials", () => Trials(Title));
        Item("Daily Hatch", () => Daily(Title));
        Item("Museum", () => Museum(0, Title));
        Item("Options", () => Settings(Title));
        Item("Credits", () => Credits(Title));
        Item("Quit", main.Quit);
        Kit.Label(page, main.OnPad ? "A  Select     B  Back" : "Enter  Select     Esc  Back", 22, Kit.BR, -40f, 30f, Theme.Cream, TextAnchor.LowerRight, 600f, 0f, false, true);
        first = top;
        Done(top);
    }

    public void Confirm(string title, string text, string yes, Action act, Action back = null)
    {
        var p = Page(title, "i_warn", 900f, 430f, back);
        Kit.Label(p, text, 30, Kit.TC, 0f, -140f, Theme.Cream, TextAnchor.UpperCenter, 760f, 120f);
        Kit.Button(p, "btn_red", Kit.BL, 60f, 50f, 380f, 96f, act, yes, 30);
        var no = Kit.Button(p, "btn_amber", Kit.BR, -60f, 50f, 380f, 96f, () => OnBack(), "Keep it", 34);
        Done(no);
    }

    // ---- map ------------------------------------------------------------------------

    public void Map()
    {
        var p = Page("Eras", "i_map");
        int open = G.ErasOpen;
        for (int i = 0; i < Content.Eras.Length; i++)
        {
            int e = i;
            var d = Content.Eras[i];
            bool can = i < open, here = P.era == i;
            var c = Kit.Button(p, here ? "card_on" : can ? "card" : "card_off", Kit.TL, 46f + i % 3 * 474f, -130f - i / 3 * 390f, 458f, 374f, () =>
            {
                if (!can) { main.Toast("i_lock", "Not yet", Loc.F("Collect {0} eggs in total.", Options.N(d.Unlock))); return; }
                Close();
                main.Travel(e);
            });
            var pic = Kit.Icon(c.transform, can ? "era_" + d.Key : "i_lock", Kit.TC, 0f, -16f, 420f, can ? null : Theme.Mute);
            pic.rectTransform.sizeDelta = new Vector2(424f, 212f);
            var ink = here ? Theme.Dark : Theme.Cream;
            Kit.Head(c.transform, d.Name, 30, Kit.TL, 24f, -238f, ink);
            Kit.Label(c.transform, can ? d.Rule : Loc.F("Opens at {0} eggs in total", Options.N(d.Unlock)), 21, Kit.TL, 24f, -276f, here ? Theme.Rust : Theme.Mute, TextAnchor.UpperLeft, 420f);
            for (int k = 0; k < d.Home.Length; k++) Kit.Icon(c.transform, $"d_{Content.Species[d.Home[k]].Key}1", Kit.TL, 18f + k * 62f, -302f, 60f, can ? null : Theme.Night);
            Kit.Label(c.transform, "lay double here", 18, Kit.TL, 28f + d.Home.Length * 62f, -324f, here ? Theme.Rust : Theme.Mute);
            if (here) first = c;
        }
        Done();
    }

    // ---- fossils ----------------------------------------------------------------------

    public void Tree(Action back = null)
    {
        var p = Page("Fossil Record", "fossil", 1720f, 980f, back);
        Kit.Head(p, Loc.F("{0} fossils to spend", Options.N(P.fossils)), 32, Kit.TR, -130f, -40f, Theme.Amber, TextAnchor.UpperRight);
        var name = Kit.Head(p, "Every age you end makes the next one stronger.", 28, Kit.BL, 50f, 62f, Theme.Cream);
        var info = Kit.Label(p, Loc.F("All fossils ever found also add {0:0}% to everything.", P.fossilTotal), 24, Kit.BL, 50f, 26f, Theme.Mute);
        int low = int.MaxValue;
        Press next = null;
        for (int i = 0; i < Content.Knots.Length; i++)
        {
            int k = i;
            var d = Content.Knots[i];
            bool have = P.knots[i], can = G.KnotOpen(i), pay = P.fossils >= d.Cost;
            float x = 270f + d.Depth * 176f, y = -140f - d.Branch * 138f;
            if (d.Depth == 0) Kit.Head(p, Content.Branches[d.Branch], 30, Kit.TL, 50f, y - 32f, Theme.Cream, TextAnchor.UpperLeft, 206f);
            if (d.Depth > 0)
            {
                var line = Kit.Box(p, "dot", Kit.TL, x - 78f, y - 46f, 86f, 9f);
                line.color = have ? Theme.Amber : can ? Theme.Green : new Color(1f, 1f, 1f, 0.12f);
                line.sprite = null;
                line.transform.SetAsFirstSibling();
                line.transform.SetSiblingIndex(1);
            }
            var b = Kit.Button(p, have ? "round_amber" : can ? "round_cream" : "round_dark", Kit.TL, x, y, 98f, 104f, () =>
            {
                if (!G.Tie(k)) { if (!have) Sound.Play("no", 0.5f); return; }
                Sound.Play("tie", 0.8f);
                Tree(back);
            }, null, 0, Glyph(d.Perk));
            if (!have) Kit.Head(p, d.Cost.ToString(), 21, Kit.TL, x + 49f - 50f, y - 104f, can && pay ? Theme.Green : Theme.Mute, TextAnchor.UpperCenter, 100f);
            b.lit = () => { name.text = Loc.T(d.Name); info.text = Loc.T(d.Text) + (have ? "" : Loc.F("   {0} fossils", d.Cost)); };
            if (can && pay && d.Cost < low) { low = d.Cost; next = b; }
        }
        if (Game.Count(P.knots) == P.knots.Length)
        {
            var dig = Kit.Button(p, G.StrataOpen && P.fossils >= G.StrataCost ? "btn_amber" : "btn_grey", Kit.BR, -50f, 26f, 420f, 84f, () =>
            {
                if (!G.Dig()) { Sound.Play("no", 0.5f); return; }
                Sound.Play("tie", 0.8f);
                Tree(back);
            }, Loc.F("Dig deeper   {0}", Options.N(G.StrataCost)), 28, "fossil");
            dig.lit = () => { name.text = Loc.F("Layer {0}", P.strata + 1); info.text = Loc.T("Each layer makes everything 25% stronger. There is no bottom."); };
            if (next == null) next = dig;
        }
        Done(next);
    }

    static string Glyph(Perk p) => p switch
    {
        Perk.Click => "i_tap", Perk.Combo => "i_music", Perk.Zone => "i_flame", Perk.Echo => "i_sound", Perk.Auto => "i_bolt", Perk.All => "i_home", Perk.Cheap => "i_chart", Perk.Milestone => "i_crown",
        Perk.Order => "i_people", Perk.Helper => "i_people", Perk.Slot => "i_fork", Perk.Patience => "i_clock", Perk.Berries => "i_star", Perk.Golden => "i_star", Perk.Crit => "i_dice", Perk.Frenzy => "i_bolt",
        Perk.Sticker => "i_book", Perk.Start => "i_play", Perk.Amber => "i_lock", Perk.Blast => "i_meteor", Perk.Fossils => "i_up", _ => "i_clock"
    };

    // ---- museum -------------------------------------------------------------------------

    public void Museum(int tab, Action back = null)
    {
        var p = Page("Museum", "i_star", 1640f, 960f, back);
        string[] names = { "Bones", "Keepsakes", "Guests" };
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            Kit.Button(p, i == tab ? "btn_amber" : "btn_grey", Kit.TL, 480f + i * 250f, -30f, 234f, 70f, () => Museum(k, back), names[i], 25);
        }
        var line = Kit.Label(p, "", 26, Kit.BC, 0f, 30f, Theme.Mute, TextAnchor.LowerCenter, 1400f);
        if (tab == 0)
        {
            line.text = Loc.F("Hit a herd of 25 or more to find a bone. Five bones rebuild the animal and add 5% to everything. {0} of 15 rebuilt.", G.Skeletons);
            for (int s = 0; s < 15; s++)
            {
                int b = P.bones[s];
                bool done = b >= Game.BonesNeeded;
                var c = Kit.Box(p, done ? "card_on" : "card", Kit.TL, 46f + s % 5 * 312f, -124f - s / 5 * 254f, 298f, 242f);
                Kit.Icon(c.transform, $"b_{Content.Species[s].Key}", Kit.TC, 0f, -6f, 160f, done ? null : b > 0 ? new Color(0.62f, 0.52f, 0.78f) : new Color(0.16f, 0.1f, 0.28f));
                Kit.Head(c.transform, Content.Species[s].Name, 19, Kit.TC, 0f, -166f, done ? Theme.Dark : Theme.Cream, TextAnchor.UpperCenter, 290f);
                for (int i = 0; i < Game.BonesNeeded; i++) Kit.Icon(c.transform, "fossil", Kit.TC, (i - 2) * 48f, -190f, 42f, i < b ? null : new Color(0f, 0f, 0f, 0.35f));
            }
        }
        else if (tab == 1)
        {
            line.text = Loc.F("Found on golden eggs, guests and surprises. Each one adds 2% to everything. {0} of 36 found.", Game.Count(P.stickers));
            for (int s = 0; s < 36; s++)
            {
                bool have = P.stickers[s];
                var c = Kit.Button(p, have ? "card" : "card_off", Kit.TL, 46f + s % 9 * 173f, -124f - s / 9 * 190f, 163f, 180f, null);
                c.quiet = true;
                if (have) Kit.Icon(c.transform, $"s_{s:00}", Kit.TC, 0f, -12f, 118f);
                else Kit.Head(c.transform, "?", 62, Kit.TC, 0f, -34f, Theme.Plum, TextAnchor.UpperCenter, 150f);
                Kit.Label(c.transform, have ? Content.Stickers[s] : "", 19, Kit.BC, 0f, 16f, Theme.Cream, TextAnchor.LowerCenter, 150f);
                int k = s;
                c.lit = () => line.text = Loc.T(have ? Loc.F("{0}, from {1}", Content.Stickers[k], Content.Eras[k / 6].Name) : Loc.F("Still out there somewhere in {0}", Content.Eras[k / 6].Name));
            }
        }
        else
        {
            line.text = Loc.T("Everybody who ever sat down at the stump.");
            for (int s = 0; s < Content.Guests.Length; s++)
            {
                var g = Content.Guests[s];
                bool met = P.guests[s];
                var c = Kit.Box(p, met ? "card" : "card_off", Kit.TL, 46f + s % 4 * 390f, -124f - s / 4 * 376f, 376f, 362f);
                Kit.Icon(c.transform, $"g_{g.Key}", Kit.TC, 0f, -10f, 200f, met ? null : Theme.Night);
                Kit.Head(c.transform, met ? g.Name : "???", 28, Kit.TC, 0f, -212f, Theme.Cream, TextAnchor.UpperCenter, 360f);
                if (met) Kit.Label(c.transform, g.Lines[0], 21, Kit.TC, 0f, -252f, Theme.Mute, TextAnchor.UpperCenter, 330f, 90f);
            }
        }
        Done();
    }

    // ---- feats ---------------------------------------------------------------------------

    public void Feats(int tab = 0, Action back = null)
    {
        var p = Page("Achievements", "i_trophy", 1560f, 950f, back);
        Kit.Button(p, tab == 0 ? "btn_amber" : "btn_grey", Kit.TL, 620f, -30f, 234f, 70f, () => Feats(0, back), "Feats", 25);
        Kit.Button(p, tab == 1 ? "btn_amber" : "btn_grey", Kit.TL, 870f, -30f, 234f, 70f, () => Feats(1, back), "Numbers", 25);
        var (_, list) = Kit.Scroll(p, Kit.TC, 0f, -126f, 1480f, 760f);
        if (tab == 0)
        {
            for (int i = 0; i < Content.Feats.Length; i++)
            {
                var f = Content.Feats[i];
                bool have = P.feats[i];
                var c = Kit.Box(list, have ? "card" : "card_off", Kit.TL, i % 3 * 494f, -(i / 3) * 122f, 482f, 114f);
                Kit.Icon(c.transform, have ? "i_trophy" : "i_lock", Kit.CL, 18f, 3f, 62f, have ? Theme.Amber : Theme.Plum);
                Kit.Head(c.transform, f.Name, 23, Kit.TL, 98f, -16f, have ? Theme.Cream : Theme.Mute, TextAnchor.UpperLeft, 370f);
                Kit.Label(c.transform, f.Text, 20, Kit.TL, 98f, -46f, Theme.Mute, TextAnchor.UpperLeft, 366f);
                if (!have) Kit.Level(Kit.Bar(c.transform, "fill_amber", Kit.BL, 96f, 16f, 360f, 14f).fill, (float)(P.stats[(int)f.Stat] / f.Need));
            }
            list.sizeDelta = new Vector2(1480f, 20f * 122f);
            Kit.Head(p, $"{Game.Count(P.feats)} / 60", 32, Kit.TR, -130f, -42f, Theme.Amber, TextAnchor.UpperRight);
        }
        else
        {
            double S(Stat s) => P.stats[(int)s];
            var rows = new (string, string)[]
            {
                ("Eggs collected", Options.N(P.laid)), ("Best eggs a second", Options.N(P.bestRate)), ("Taps", Options.N(S(Stat.Clicks))), ("Taps while just right", Options.N(S(Stat.Perfect))), ("Lucky taps", Options.N(S(Stat.Crits))),
                ("Best combo", Options.N(S(Stat.BestCombo))), ("Times it got too hot", Options.N(S(Stat.Burnt))), ("Guests served", Options.N(S(Stat.Orders))), ("Guests lost", Options.N(S(Stat.Missed))), ("Golden eggs", Options.N(S(Stat.Golden))),
                ("Surprises", Options.N(S(Stat.Events))), ("Thieves shooed", Options.N(S(Stat.Thieves))), ("Berries picked", Options.N(P.berryTotal)), ("Fossils found", Options.N(P.fossilTotal)), ("Ages ended", P.impacts.ToString()),
                ("Best strike", Loc.F("{0:0}% of the valley", S(Stat.BestAim))), ("Trials finished", Loc.F("{0:0} of 8", S(Stat.Trials))), ("Daily hatches", Options.N(S(Stat.Dailies))), ("Time in the valley", Numbers.Time(P.seconds))
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var c = Kit.Box(list, "card", Kit.TL, i % 2 * 742f, -(i / 2) * 76f, 730f, 68f);
                Kit.Label(c.transform, rows[i].Item1, 25, Kit.CL, 26f, 3f, Theme.Mute, TextAnchor.MiddleLeft);
                Kit.Head(c.transform, rows[i].Item2, 26, Kit.CR, -26f, 3f, Theme.Cream, TextAnchor.MiddleRight);
            }
            list.sizeDelta = new Vector2(1480f, 10f * 76f);
        }
        Done();
    }

    // ---- trials --------------------------------------------------------------------------

    static readonly Color[] medals = { new(0.3f, 0.22f, 0.42f), new(0.8f, 0.5f, 0.32f), new(0.82f, 0.86f, 0.94f), new(1f, 0.78f, 0.25f) };

    public void Trials(Action back = null)
    {
        var p = Page("Trials", "i_trophy", 1560f, 930f, back);
        for (int i = 0; i < 8; i++)
        {
            int k = i;
            var t = Content.Trials[i];
            var c = Kit.Button(p, "card", Kit.TL, 44f + i % 4 * 370f, -128f - i / 4 * 390f, 358f, 374f, () => { Close(); main.StartTrial(k); });
            Kit.Icon(c.transform, t.Icon, Kit.TL, 24f, -22f, 84f, Theme.Amber);
            Kit.Icon(c.transform, "i_trophy", Kit.TR, -22f, -26f, 72f, medals[P.trials[i]]);
            Kit.Head(c.transform, t.Name, 28, Kit.TL, 24f, -122f, Theme.Cream, TextAnchor.UpperLeft, 312f);
            Kit.Label(c.transform, t.Rule, 21, Kit.TL, 24f, -162f, Theme.Mute, TextAnchor.UpperLeft, 312f, 110f);
            Kit.Label(c.transform, Loc.F("Goal: {0} eggs", Options.N(t.Goal)), 21, Kit.BL, 24f, 60f, Theme.Cream, TextAnchor.LowerLeft);
            Kit.Label(c.transform, Loc.F("Gold under {0}", Numbers.Time(t.Par)), 21, Kit.BL, 24f, 30f, Theme.Amber, TextAnchor.LowerLeft);
            if (i == 0) first = c;
        }
        Kit.Label(p, "Everyone starts equal here. Your valley keeps laying while you are away.", 23, Kit.BC, 0f, 18f, Theme.Mute, TextAnchor.LowerCenter, 1200f);
        Done();
    }

    public void Daily(Action back = null)
    {
        var g = Game.ForDaily(new Profile(), Save.Today);
        bool done = P.dailyDone == Save.Today;
        var p = Page("Daily Hatch", "i_dice", 940f, 620f, back);
        Kit.Label(p, DateTime.Now.ToString("dddd, d MMMM", System.Globalization.CultureInfo.GetCultureInfo(Options.Spanish ? "es-PA" : "en-US")), 28, Kit.TC, 0f, -130f, Theme.Mute, TextAnchor.UpperCenter);
        Kit.Label(p, Loc.Rules(Game.Describe(g.Rules)), 32, Kit.TC, 0f, -186f, Theme.Cream, TextAnchor.UpperCenter, 780f, 120f);
        Kit.Head(p, Loc.F("Collect {0} eggs", Options.N(g.Goal)), 40, Kit.TC, 0f, -318f, Theme.Amber, TextAnchor.UpperCenter);
        Kit.Label(p, done ? Loc.F("Done today in {0}. Try to beat it.", Numbers.Time(P.dailyBest)) : "First finish of the day pays 30 berries.", 25, Kit.TC, 0f, -384f, done ? Theme.Green : Theme.Mute, TextAnchor.UpperCenter);
        Done(Kit.Button(p, "btn_amber", Kit.BC, 0f, 44f, 400f, 104f, () => { Close(); main.StartDaily(); }, done ? "Again" : "Play", 40));
    }

    public void Result(Game g, int won)
    {
        bool daily = g.Mode == Mode.Daily;
        var p = Page(daily ? "Hatched!" : won == 3 ? "Gold!" : won == 2 ? "Silver!" : "Bronze!", "i_trophy", 860f, 560f, main.BackHome);
        Kit.Icon(p, daily ? "i_egg" : "i_trophy", Kit.TC, 0f, -120f, 150f, daily ? null : medals[Mathf.Clamp(won, 0, 3)]);
        Kit.Head(p, Numbers.Time(g.R.seconds), 54, Kit.TC, 0f, -284f, Theme.Cream, TextAnchor.UpperCenter);
        Kit.Label(p, daily ? won > 0 ? Loc.F("+{0} berries", won) : Loc.F("Best today: {0}", Numbers.Time(P.dailyBest)) : won == 3 ? "This medal adds 20% to your valley." : Loc.F("Gold is under {0}.", Numbers.Time(Content.Trials[g.Trial].Par)), 27, Kit.TC, 0f, -356f, Theme.Mute, TextAnchor.UpperCenter);
        Done(Kit.Button(p, "btn_amber", Kit.BC, 0f, 44f, 400f, 100f, main.BackHome, "Go home", 36));
        Sound.Play("era", 0.8f);
    }

    // ---- small ones ---------------------------------------------------------------------------

    public void Posting(int helper)
    {
        var d = Content.Helpers[helper];
        var p = Page(d.Name, $"d_{d.Key}1", 1240f, 800f);
        Kit.Label(p, Loc.F("{0}, anywhere. Where should {1} help? Favourite company: {2}.", d.Trait, d.Name, Content.Species[d.Favourite].Name), 24, Kit.TL, 46f, -112f, Theme.Mute);
        int n = 0;
        void Place(int post, string icon, string name)
        {
            int who = Array.IndexOf(P.posts, post);
            var c = Kit.Button(p, P.posts[helper] == post ? "card_on" : "card", Kit.TL, 46f + n % 6 * 192f, -166f - n / 6 * 196f, 182f, 186f, () => { G.Post(helper, post); main.Valley.Sync(); main.Hud.Shop.Refresh(); Close(); });
            Kit.Icon(c.transform, icon, Kit.TC, 0f, -10f, 112f, icon == "i_clock" ? Theme.Mute : null);
            Kit.Label(c.transform, name, 16, Kit.BC, 0f, 36f, P.posts[helper] == post ? Theme.Dark : Theme.Cream, TextAnchor.LowerCenter, 176f);
            if (who >= 0 && who != helper && post >= 0) Kit.Icon(c.transform, $"d_{Content.Helpers[who].Key}1", Kit.TR, 4f, 4f, 62f);
            if (post == d.Favourite) Kit.Icon(c.transform, "i_star", Kit.TL, 8f, -8f, 34f, Theme.Amber);
            n++;
        }
        Place(-1, "i_clock", "Rest");
        Place(Content.Touch, "i_egg", "Warm the egg");
        Place(Content.Counter, "r_feast", "Serve guests");
        for (int s = 0; s < Content.Species.Length; s++) if (main.Town.R.own[s] > 0) Place(s, $"d_{Content.Species[s].Key}1", Content.Species[s].Name);
        Done();
    }

    public void Away(double seconds, double earned)
    {
        var p = Page("Welcome back", "nest", 820f, 520f);
        Kit.Label(p, Loc.F("You were gone {0}. They kept laying.", Numbers.Time(seconds)), 28, Kit.TC, 0f, -140f, Theme.Cream, TextAnchor.UpperCenter, 700f);
        Kit.Icon(p, "i_egg", Kit.TC, -190f, -200f, 120f);
        Kit.Head(p, "+" + Options.N(earned), 62, Kit.TC, 60f, -220f, Theme.Amber, TextAnchor.UpperCenter, 600f);
        Kit.Label(p, Loc.F("The valley works alone for up to {0:0.#} hours.", G.OfflineHours), 21, Kit.TC, 0f, -330f, Theme.Mute, TextAnchor.UpperCenter, 700f);
        Done(Kit.Button(p, "btn_amber", Kit.BC, 0f, 40f, 340f, 96f, Close, "Collect", 36));
        Sound.Play("golden", 0.7f);
    }

    public void Pause()
    {
        bool home = main.Game.Home;
        var p = Page(home ? "Menu" : "Paused", home ? "i_gear" : "i_pause", 620f, home ? 820f : 560f);
        float y = -130f;
        Press Item(string t, string style, Action a) { var b = Kit.Button(p, style, Kit.TC, 0f, y, 500f, 92f, a, t, 34); y -= 106f; return b; }
        var top = Item("Back to the valley", "btn_amber", Close);
        if (main.Game.Home)
        {
            Item("Trials", "btn_grey", () => Trials(Pause));
            Item("Daily Hatch", "btn_grey", () => Daily(Pause));
            Item("Fossil Record", "btn_grey", () => Tree(Pause));
        }
        else Item("Give up", "btn_red", main.BackHome);
        Item("Options", "btn_grey", () => Settings(Pause));
        Item("Save and leave", "btn_grey", main.ToTitle);
        Done(top);
    }

    public void Settings(Action back)
    {
        var p = Page("Options", "i_gear", 1500f, 940f, back);
        float x = 60f, y = -136f;
        void Bar(string name, float v, Action<float> set)
        {
            Kit.Label(p, name, 28, Kit.TL, x, y - 12f, Theme.Cream);
            Kit.Slider(p, Kit.TL, x + 270f, y + 2f, 390f, v, set);
            y -= 88f;
        }
        Press Pick(string name, string note, Func<string> value, Action next, Func<bool> lit)
        {
            Kit.Label(p, name, 28, Kit.TL, x, y, Theme.Cream);
            Kit.Label(p, note, 19, Kit.TL, x, y - 36f, Theme.Mute);
            Press b = null;
            void Paint()
            {
                bool on = lit();
                b.label.text = Loc.T(value());
                b.GetComponent<Image>().sprite = Kit.Sprite(on ? "btn_green" : "btn_grey");
                b.label.color = on ? Theme.Dark : Theme.Cream;
            }
            b = Kit.Button(p, "btn_grey", Kit.TL, x + 470f, y + 4f, 190f, 66f, () => { next(); Paint(); }, "", 24);
            Paint();
            y -= 88f;
            return b;
        }
        void Flip(string name, string note, Func<bool> get, Action<bool> set) => Pick(name, note, () => get() ? "On" : "Off", () => set(!get()), get);

        string[] styles = { "12.8M", "12.8 million", "1.28e+7" };
        Bar("Music", Options.Music, v => Options.Music = v);
        Bar("Sound", Options.Sfx, v => Options.Sfx = v);
        var speak = Pick("Language", "Changes right away.", () => Options.Spanish ? "Español" : "English", () => { }, () => false);
        speak.act = () => { Options.Spanish = !Options.Spanish; main.Retell(); Settings(back); };
        Pick("Big numbers", "How large amounts are written.", () => Options.Style == 1 ? Loc.Words(styles[1]) : styles[Options.Style], () => Options.Style = (Options.Style + 1) % 3, () => false);
        Flip("Light graphics", "Runs cooler and saves battery.", () => Options.Light, v => Options.Light = v);
        Flip("Full screen", "", () => Options.Full, v => Options.Full = v);
        x = 780f;
        y = -136f;
        Flip("Hold to tap", "Keep it pressed. It never overheats.", () => Options.Hold, v => Options.Hold = v);
        Flip("Auto aim", "The meteor finds the best spots.", () => Options.AutoAim, v => Options.AutoAim = v);
        Flip("Less motion", "No shaking, no drifting, no flashes.", () => Options.Calm, v => Options.Calm = v);
        Flip("Stronger text", "Bigger, with outlines.", () => Options.Contrast, v => { Options.Contrast = v; });
        Flip("Vibration", "Only with a gamepad.", () => Options.Rumble, v => Options.Rumble = v);
        Kit.Label(p, "Move your valley to another computer", 28, Kit.TL, x, y, Theme.Cream);
        Kit.Label(p, "Copy the code here and paste it there.", 19, Kit.TL, x, y - 36f, Theme.Mute);
        Kit.Button(p, "btn_grey", Kit.TL, x, y - 76f, 320f, 76f, () => { main.Store(); GUIUtility.systemCopyBuffer = Save.Export(); main.Toast("i_check", "Copied", "Keep that code somewhere safe."); Sound.Play("tie", 0.6f); }, "Copy code", 26);
        Kit.Button(p, "btn_grey", Kit.TL, x + 340f, y - 76f, 320f, 76f, () => Confirm("Use this code?", "It replaces the valley on this computer.", "Replace it", () =>
        {
            if (Save.Import(GUIUtility.systemCopyBuffer)) main.Fresh();
            else Confirm("That code does not work", "Copy it again from the other computer. Nothing here has changed.", "Close", () => Settings(back), () => Settings(back));
        }, () => Settings(back)), "Paste code", 26);
        Kit.Label(p, Loc.F("Version {0}", Application.version), 19, Kit.BC, 0f, 22f, Theme.Mute, TextAnchor.LowerCenter);
        Done();
    }

    public void Credits(Action back)
    {
        var p = Page("Boomasaur", null, 980f, 620f, back);
        Kit.Head(p, "A game by Christian Xavier Nieto", 36, Kit.TC, 0f, -180f, Theme.Amber, TextAnchor.UpperCenter);
        Kit.Label(p, "Titan One by Rodrigo Fuenzalida\nNunito by The Nunito Project Authors\nBoth under the SIL Open Font License 1.1", 26, Kit.TC, 0f, -270f, Theme.Cream, TextAnchor.UpperCenter, 820f, 140f);
        Kit.Label(p, "Two of the dinosaurs in this game are not dinosaurs. They know.", 23, Kit.BC, 0f, 60f, Theme.Mute, TextAnchor.LowerCenter);
        Done();
    }
}

public class Lit : MonoBehaviour
{
    public Text text;
    public Image mark;

    void Update()
    {
        bool on = transform.localScale.x > 1.015f;
        text.color = on ? Theme.Amber : Theme.Cream;
        mark.enabled = on;
        text.rectTransform.anchoredPosition = Vector2.Lerp(text.rectTransform.anchoredPosition, new Vector2(on ? 48f : 34f, 0f), 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
    }
}
