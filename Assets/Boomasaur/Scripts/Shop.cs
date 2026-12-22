using System;
using System.Collections.Generic;
using Boom.Core;
using UnityEngine;
using UnityEngine.UI;

/// The panel on the right: dinosaurs, upgrades, helpers and kitchen.
public class Shop
{
    sealed class Row
    {
        public RectTransform root;
        public Image back, icon;
        public Text name, price, side, note;
        public Press press;
        public Func<bool> can;
        public Action paint;
    }

    static readonly string[] tabs = { "i_home", "i_up", "i_people", "i_fork" }, titles = { "The Herd", "Upgrades", "Helpers", "Kitchen" };
    static readonly int[] amounts = { 1, 10, 100, 0 };

    public readonly RectTransform Root;
    readonly Main main;
    readonly RectTransform list;
    readonly ScrollRect scroll;
    readonly Text title;
    readonly RectTransform bulk;
    readonly Press[] tabButtons = new Press[4], bulkButtons = new Press[4];
    readonly Image[] news = new Image[4];
    readonly List<Row> rows = new();
    int tab, amount;
    string shape;

    Game G => main.Game;

    public Shop(Transform parent, Main main)
    {
        this.main = main;
        Root = Kit.Rect(parent, "Shop", Kit.TR, -20f, -20f, 480f, 1040f);
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            tabButtons[i] = Kit.Button(Root, "tab", Kit.TL, 12f + i * 114f, 0f, 108f, 92f, () => Open(k), null, 0, tabs[i]);
            news[i] = Kit.Icon(tabButtons[i].transform, "dot", Kit.TR, -8f, -8f, 26f, Theme.Amber);
            news[i].enabled = false;
        }
        var panel = Kit.Box(Root, "panel", Kit.TL, 0f, -76f, 480f, 964f, true);
        title = Kit.Head(panel.transform, "", 36, Kit.TL, 28f, -20f, Theme.Cream, TextAnchor.UpperLeft, 192f);
        bulk = Kit.Rect(panel.transform, "Bulk", Kit.TR, -20f, -18f, 230f, 46f);
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            bulkButtons[i] = Kit.Button(bulk, "btn_grey", Kit.TL, i * 58f, 0f, 54f, 46f, () => { amount = k; Refresh(); }, amounts[i] == 0 ? "Max" : amounts[i].ToString(), amounts[i] == 0 ? 17 : 20);
        }
        (scroll, list) = Kit.Scroll(panel.transform, Kit.TL, 14f, -78f, 452f, 868f);
        Open(0);
    }

    public void Open(int t)
    {
        tab = Mathf.Clamp(t, 0, 3);
        shape = null;
        scroll.verticalNormalizedPosition = 1f;
        for (int i = 0; i < 4; i++)
        {
            tabButtons[i].GetComponent<Image>().sprite = Kit.Sprite(i == tab ? "tab_on" : "tab");
            tabButtons[i].icon.color = i == tab ? Theme.Dark : Theme.Mute;
        }
        title.text = Loc.T(titles[tab]);
        bulk.gameObject.SetActive(tab == 0);
        Refresh();
    }

    public void Next(int d) => Open((tab + d + 4) % 4);

    public void Refresh()
    {
        string now = tab + ":" + Shape();
        if (now != shape) { shape = now; Rebuild(); }
        for (int i = 0; i < 4; i++) bulkButtons[i].GetComponent<Image>().sprite = Kit.Sprite(i == amount ? "btn_amber" : "btn_grey");
        for (int i = 0; i < 4; i++) bulkButtons[i].label.color = i == amount ? Theme.Dark : Theme.Cream;
        for (int i = 1; i < 4; i++) news[i].enabled = i != tab && Ready(i);
        foreach (var r in rows)
        {
            r.paint();
            bool can = r.can();
            r.back.sprite = Kit.Sprite(can ? "card" : "card_off");
            r.icon.color = can ? Color.white : new Color(0.72f, 0.66f, 0.8f);
            r.name.color = can ? Theme.Cream : Theme.Mute;
            r.price.color = can ? Theme.Green : Theme.Red;
        }
    }

    /// Something in a closed tab can be bought for the first time.
    bool Ready(int t)
    {
        if (t == 1) { for (int i = 0; i < Content.Upgrades.Length; i++) if (G.UpgradeOpen(i) && G.R.eggs >= G.UpgradeCost(i)) return true; return false; }
        if (!G.Home) return false;
        if (t == 2) { for (int i = 0; i < Content.Helpers.Length; i++) if (G.HelperKnown(i) && G.P.helpers[i] == 0 && G.P.berries >= G.HelperCost(i)) return true; return false; }
        for (int i = 0; i < Content.Recipes.Length; i++) if (G.RecipeKnown(i) && G.P.recipes[i] == 0 && G.P.berries >= G.RecipeCost(i)) return true;
        return false;
    }

    string Shape()
    {
        var s = new System.Text.StringBuilder();
        if (tab == 0) for (int i = 0; i < Content.Species.Length; i++) s.Append(G.Visible(i) ? Game.Stage(G.R.own[i]) : 9);
        if (tab == 1) for (int i = 0; i < Content.Upgrades.Length; i++) s.Append(G.UpgradeOpen(i) ? '1' : '0');
        if (tab == 2) for (int i = 0; i < Content.Helpers.Length; i++) s.Append(G.HelperKnown(i) ? '1' : '0');
        if (tab == 3) for (int i = 0; i < Content.Recipes.Length; i++) s.Append(G.RecipeKnown(i) ? '1' : '0');
        return s.ToString();
    }

    void Rebuild()
    {
        Kit.Wipe(list);
        rows.Clear();
        if (!G.Home && tab >= 2) { Empty("Helpers and kitchen stay home during a trial."); return; }
        switch (tab)
        {
            case 0: Herd(); break;
            case 1: Upgrades(); break;
            case 2: Helpers(); break;
            default: Kitchen(); break;
        }
        list.sizeDelta = new Vector2(452f, rows.Count * 118f + 6f);
        if (rows.Count == 0) Empty(tab == 1 ? "Nothing new yet. Grow a herd and look again." : "Nobody here yet.");
    }

    void Empty(string text)
    {
        list.sizeDelta = new Vector2(452f, 200f);
        Kit.Label(list, text, 26, Kit.TC, 0f, -60f, Theme.Mute, TextAnchor.UpperCenter, 380f, 120f);
    }

    Row Add(string icon, string name, Func<bool> can, Action buy, Action<Row> paint)
    {
        var r = new Row { can = can };
        r.back = Kit.Box(list, "card", Kit.TL, 4f, -rows.Count * 118f, 444f, 112f, true);
        r.root = r.back.rectTransform;
        var b = r.back.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        r.press = r.back.gameObject.AddComponent<Press>();
        r.press.grow = 1.015f;
        r.press.quiet = true;
        r.press.act = () => { if (can()) { buy(); Refresh(); main.Bought(); } else r.press.Refuse(); };
        r.icon = Kit.Icon(r.root, icon, Kit.CL, 8f, 3f, 96f);
        r.name = Kit.Head(r.root, name, 25, Kit.TL, 114f, -15f, Theme.Cream, TextAnchor.UpperLeft, tab == 0 ? 236f : tab == 1 ? 316f : 206f);
        r.price = Kit.Label(r.root, "", 23, Kit.TL, 114f, -46f, Theme.Green, TextAnchor.UpperLeft, tab == 1 ? 316f : 210f);
        r.note = Kit.Label(r.root, "", 20, Kit.TL, 114f, -75f, Theme.Mute, TextAnchor.UpperLeft, tab == 2 ? 290f : 316f);
        r.side = Kit.Head(r.root, "", 38, Kit.CR, -18f, 8f, Theme.Amber, TextAnchor.MiddleRight, 130f);
        r.paint = () => paint(r);
        rows.Add(r);
        return r;
    }

    int Count(int s)
    {
        int n = amounts[amount] == 0 ? Mathf.Max(1, G.MaxBuy(s)) : amounts[amount];
        return Mathf.Max(1, Mathf.Min(n, Mathf.Max(1, G.Room(s))));
    }

    void Herd()
    {
        Add("i_tap", "Stronger Tap", () => G.R.eggs >= G.ClickCost(), () => G.BuyClick(), r =>
        {
            r.icon.color = Theme.Cream;
            r.price.text = Options.N(G.ClickCost());
            r.note.text = Loc.F("One tap is worth {0}", Options.N(G.PlainTouch));
            r.side.text = G.R.click.ToString();
        });
        Add("fossil", "Pecking Bird", () => G.R.eggs >= G.AutoCost(), () => G.BuyAuto(), r =>
        {
            r.price.text = Options.N(G.AutoCost());
            r.note.text = Loc.F("Taps by itself: {0} a second", Options.N(G.SticksRate));
            r.side.text = G.R.auto.ToString();
        });
        Add("i_golden", "Richer Eggs", () => G.R.eggs >= G.ValueCost, () => G.BuyValue(), r =>
        {
            r.price.text = Options.N(G.ValueCost);
            r.note.text = Loc.T("Everything is worth double");
            r.side.text = G.R.value.ToString();
        });
        for (int i = 0; i < Content.Species.Length; i++)
        {
            if (!G.Visible(i)) continue;
            int s = i;
            bool met = G.R.own[s] > 0 || G.R.laid >= Content.Species[s].Cost * 0.3 || s == G.Rules.banned;
            var row = Add($"d_{Content.Species[s].Key}{Game.Stage(G.R.own[s])}", Content.Species[s].Name, () => G.Room(s) > 0 && G.R.eggs >= G.SpeciesCost(s, Count(s)), () => G.Buy(s, Count(s)), r =>
            {
                int n = Count(s);
                r.price.text = G.Room(s) == 0 ? Loc.T("Valley full") : Options.N(G.SpeciesCost(s, n)) + (n > 1 ? $"  x{n}" : "");
                r.note.text = G.R.own[s] == 0 ? Loc.T(Content.Species[s].Blurb) : Loc.F("{0} a second, +{1}", Options.N(G.RateOf(s)), Options.N(G.GainOf(s) * n));
                r.side.text = G.R.own[s] > 0 ? G.R.own[s].ToString() : "";
            });
            if (!met) row.icon.color = Theme.Night;
        }
    }

    void Upgrades()
    {
        var open = new List<int>();
        for (int i = 0; i < Content.Upgrades.Length; i++) if (G.UpgradeOpen(i)) open.Add(i);
        open.Sort((a, b) => G.UpgradeCost(a).CompareTo(G.UpgradeCost(b)));
        foreach (int id in open)
        {
            var u = Content.Upgrades[id];
            string icon = u.Kind switch { UpgradeKind.Species => $"d_{Content.Species[u.Target].Key}1", UpgradeKind.Touch => "i_tap", UpgradeKind.Auto => "fossil", _ => "nest" };
            Add(icon, u.Name, () => G.R.eggs >= G.UpgradeCost(id), () => { if (G.BuyUpgrade(id)) Sound.Play("upgrade", 0.6f); }, r =>
            {
                r.price.text = Options.N(G.UpgradeCost(id));
                r.note.text = u.Kind == UpgradeKind.Species ? Content.Species[u.Target].Name + " x2" : Loc.T(u.Text);
            });
        }
    }

    void Helpers()
    {
        for (int i = 0; i < Content.Helpers.Length; i++)
        {
            if (!G.HelperKnown(i)) continue;
            int h = i;
            var d = Content.Helpers[h];
            var row = Add($"d_{d.Key}1", d.Name, () => G.P.helpers[h] < Game.HelperMax && G.P.berries >= G.HelperCost(h), () => { if (G.Train(h)) { Sound.Play("upgrade", 0.6f); if (G.P.helpers[h] == 1) main.Say(d.Key, d.Line); } }, r =>
            {
                int l = G.P.helpers[h];
                r.price.text = Loc.T(l >= Game.HelperMax ? "Fully trained" : l == 0 ? Loc.F("Befriend: {0} berries", Options.N(G.HelperCost(h))) : Loc.F("Train: {0} berries", Options.N(G.HelperCost(h))));
                r.note.text = Loc.T(d.Trait);
                r.side.text = "";
            });
            if (G.P.helpers[h] == 0) continue;
            Kit.Button(row.root, "btn_amber", Kit.CR, -14f, 12f, 92f, 58f, () => main.Screens.Posting(h), Loc.F("Lv {0}", G.P.helpers[h]), 22);
            int post = G.P.posts[h];
            if (post >= 0) Kit.Icon(row.root, post == Content.Touch ? "i_tap" : post == Content.Counter ? "i_fork" : $"d_{Content.Species[post].Key}1", Kit.BR, -18f, 5f, 40f, post >= Content.Species.Length ? Theme.Amber : null);
        }
        if (rows.Count < Content.Helpers.Length)
            Add("i_lock", "Someone Else", () => false, () => { }, r => { r.price.text = Loc.T("Not here yet"); r.note.text = Loc.T("Grow a new species first."); });
    }

    public string Where(int h)
    {
        int p = G.P.posts[h];
        return p < 0 ? Loc.T("Resting") : p == Content.Touch ? Loc.T("Warming the egg") : p == Content.Counter ? Loc.T("Serving guests") : Loc.F("With {0}", Content.Species[p].Name);
    }

    void Kitchen()
    {
        for (int i = 0; i < Content.Recipes.Length; i++)
        {
            if (!G.RecipeKnown(i)) continue;
            int k = i;
            var d = Content.Recipes[k];
            var row = Add("r_" + d.Key, d.Name, () => G.P.recipes[k] < Game.RecipeMax && G.P.berries >= G.RecipeCost(k), () => { if (G.Learn(k)) Sound.Play("upgrade", 0.6f); }, r =>
            {
                int l = G.P.recipes[k];
                r.price.text = Loc.T(l >= Game.RecipeMax ? "Perfected" : Loc.F("{0}: {1} berries", (l == 0 ? "Learn" : "Improve"), Options.N(G.RecipeCost(k))));
                r.note.text = Loc.T(Effect(k, Mathf.Max(1, l)) + (l > 0 ? Loc.F("   level {0}", l) : ""));
            });
            if (G.P.recipes[k] == 0) continue;
            bool on = G.P.menu.Contains(k);
            Kit.Button(row.root, on ? "btn_green" : "btn_grey", Kit.CR, -14f, 12f, 104f, 58f, () =>
            {
                if (!G.Serve(k)) { main.Toast("i_fork", "The menu is full", Loc.F("It holds {0} dishes. Take one off first.", G.MenuSlots)); return; }
                shape = null;
                Refresh();
            }, on ? "On menu" : "Serve", 20);
        }
    }

    public static string Effect(int recipe, int level)
    {
        var d = Content.Recipes[recipe];
        double p = Game.RecipePower(recipe, level);
        bool whole = d.Perk is Perk.Combo or Perk.Offline;
        return string.Format(Loc.T(d.Text), Math.Round(whole ? p : p * 100, 1));
    }
}
