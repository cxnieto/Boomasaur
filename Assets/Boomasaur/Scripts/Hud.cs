using System.Collections.Generic;
using Boom.Core;
using UnityEngine;
using UnityEngine.UI;

/// Everything around the egg: money, guests, warmth, combo, surprises and messages.
public class Hud
{
    sealed class Ticket
    {
        public RectTransform root;
        public Image back, face, dish, time, berry;
        public Text name, need, pay, gift;
        public Order order;
    }

    public readonly RectTransform Root;
    public readonly Shop Shop;
    readonly Main main;
    readonly RectTransform floats, toasts, happening, buffRow, goal, gauge, tickets_, nav;
    readonly Text eggs, rate, berries, combo, warm, hTitle, hText, hCount, goalText, boomText;
    readonly Image zone, needle, heat, hTime, boomFill, spend;
    readonly Press hYes, hNo, boom;
    readonly Ticket[] tickets = new Ticket[Game.OrderSlots];
    readonly Queue<(string icon, string head, string text)> waiting = new();
    readonly List<(RectTransform root, float until)> shown = new();
    readonly RectTransform dialogue;
    readonly Coach coach;
    readonly Image speaker;
    readonly Text speech, who;
    double shownEggs;
    float talkUntil;
    string buffShape;

    Game G => main.Game;

    public Hud(Main main)
    {
        this.main = main;
        Root = Kit.Canvas("Hud", 0);

        var bank = Kit.Box(Root, "panel", Kit.TL, 20f, -20f, 520f, 146f);
        Kit.Icon(bank.transform, "i_egg", Kit.CL, 12f, 4f, 116f);
        eggs = Kit.Head(bank.transform, "0", 60, Kit.TL, 134f, -18f, Theme.Cream);
        rate = Kit.Label(bank.transform, "", 26, Kit.TL, 136f, -90f, Theme.Amber);
        Kit.Icon(bank.transform, "berry", Kit.TR, -22f, -16f, 62f);
        berries = Kit.Head(bank.transform, "0", 28, Kit.TR, -18f, -82f, Theme.Rose, TextAnchor.UpperCenter, 70f);

        tickets_ = Kit.Rect(Root, "Tickets", Kit.TL, 20f, -184f, 340f, 420f);
        for (int i = 0; i < tickets.Length; i++)
        {
            int k = i;
            var t = tickets[i] = new Ticket();
            t.back = Kit.Box(tickets_, "card", Kit.TL, 0f, -i * 132f, 340f, 122f, true);
            t.root = t.back.rectTransform;
            var b = t.back.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            var p = t.back.gameObject.AddComponent<Press>();
            p.quiet = true;
            p.grow = 1.025f;
            p.act = () => Deliver(k, p);
            t.face = Kit.Icon(t.root, "d_compy0", Kit.CL, 6f, 4f, 100f);
            t.name = Kit.Head(t.root, "", 23, Kit.TL, 112f, -12f, Theme.Cream, TextAnchor.UpperLeft, 154f);
            t.dish = Kit.Icon(t.root, "r_fern", Kit.TR, -12f, -12f, 60f);
            t.need = Kit.Label(t.root, "", 21, Kit.TL, 112f, -42f, Theme.Cream, TextAnchor.UpperLeft, 156f);
            t.pay = Kit.Label(t.root, "", 21, Kit.TL, 112f, -68f, Theme.Green, TextAnchor.UpperLeft, 126f);
            t.berry = Kit.Icon(t.root, "berry", Kit.TL, 246f, -66f, 32f);
            t.gift = Kit.Label(t.root, "", 21, Kit.TL, 282f, -68f, Theme.Rose, TextAnchor.UpperLeft, 46f);
            t.time = Kit.Bar(t.root, "fill_green", Kit.BL, 110f, 16f, 212f, 16f).fill;
        }

        nav = Kit.Rect(Root, "Nav", Kit.BL, 24f, 22f, 900f, 130f);
        boom = Kit.Button(nav, "btn_red", Kit.BL, 0f, 0f, 250f, 112f, main.AskStrike);
        Kit.Icon(boom.transform, "meteor", Kit.CL, 10f, 4f, 88f);
        Kit.Head(boom.transform, "Meteor", 28, Kit.TL, 104f, -20f, Theme.Cream, TextAnchor.UpperLeft, 132f);
        boomText = Kit.Label(boom.transform, "", 19, Kit.TL, 104f, -54f, Theme.Cream, TextAnchor.UpperLeft, 132f);
        boomFill = Kit.Bar(boom.transform, "fill_heat", Kit.BL, 102f, 20f, 132f, 14f).fill;
        string[] icons = { "fossil", "i_map", "i_star", "i_trophy", "i_gear" }, words = { "Fossils", "Eras", "Museum", "Feats", "Menu" };
        System.Action[] acts = { main.OpenTree, main.OpenMap, main.OpenMuseum, main.OpenFeats, main.OpenPause };
        for (int i = 0; i < 5; i++)
        {
            var b = Kit.Button(nav, "round_dark", Kit.BL, 268f + i * 102f, 18f, 90f, 96f, acts[i], null, 0, icons[i]);
            Kit.Label(nav, words[i], 20, Kit.BL, 258f + i * 102f, -10f, Theme.Cream, TextAnchor.LowerCenter, 110f, 0f, false, true);
            if (i == 0) spend = Kit.Icon(b.transform, "dot", Kit.TR, 6f, 4f, 30f, Theme.Amber);
        }

        gauge = Kit.Rect(Root, "Gauge", Kit.BC, -230f, 150f, 520f, 90f);
        var trough = Kit.Bar(gauge, "fill_heat", Kit.BC, 0f, 0f, 520f, 40f);
        heat = trough.fill;
        zone = Kit.Box(trough.back.transform, "zone", Kit.CL, 0f, 0f, 60f, 44f);
        zone.color = new Color(1f, 1f, 1f, 0.55f);
        needle = Kit.Icon(trough.back.transform, "i_egg", Kit.CL, 0f, 2f, 62f);
        needle.rectTransform.pivot = Kit.CC;
        warm = Kit.Head(gauge, "", 26, Kit.TC, 0f, 16f, Theme.Cream, TextAnchor.UpperCenter, 520f, true);
        combo = Kit.Head(gauge, "", 32, Kit.CR, 190f, -20f, Theme.Amber, TextAnchor.MiddleLeft, 180f, true);

        happening = Kit.Box(Root, "panel", Kit.TC, 20f, -20f, 820f, 128f).rectTransform;
        hTitle = Kit.Head(happening, "", 32, Kit.TL, 28f, -14f, Theme.Amber, TextAnchor.UpperLeft, 560f);
        hText = Kit.Label(happening, "", 24, Kit.TL, 28f, -56f, Theme.Cream, TextAnchor.UpperLeft, 764f);
        hCount = Kit.Head(happening, "", 34, Kit.TR, -28f, -12f, Theme.Cream, TextAnchor.UpperRight, 200f);
        hTime = Kit.Bar(happening, "fill_amber", Kit.BL, 26f, 20f, 768f, 16f).fill;
        hYes = Kit.Button(happening, "btn_amber", Kit.BR, -160f, -46f, 210f, 62f, main.YesHappening, "Accept", 24);
        hNo = Kit.Button(happening, "btn_grey", Kit.BR, -26f, -46f, 124f, 62f, main.NoHappening, "No", 24);
        happening.gameObject.SetActive(false);

        goal = Kit.Box(Root, "panel", Kit.TC, 20f, -20f, 520f, 92f).rectTransform;
        goalText = Kit.Head(goal, "", 28, Kit.CC, 0f, 4f, Theme.Cream, TextAnchor.MiddleCenter, 500f);
        goal.gameObject.SetActive(false);

        buffRow = Kit.Rect(Root, "Buffs", Kit.TL, 556f, -24f, 300f, 60f);
        floats = Kit.Fill(Root, "Floats");
        toasts = Kit.Rect(Root, "Toasts", Kit.BC, -230f, 262f, 560f, 300f);

        dialogue = Kit.Box(Root, "bubble", Kit.BC, -230f, 252f, 760f, 132f, true).rectTransform;
        speaker = Kit.Icon(dialogue, "d_dodo1", Kit.CL, -26f, 8f, 156f);
        who = Kit.Head(dialogue, "", 25, Kit.TL, 146f, -14f, Theme.Rust);
        speech = Kit.Label(dialogue, "", 26, Kit.TL, 146f, -46f, Theme.Dark, TextAnchor.UpperLeft, 590f, 70f);
        dialogue.gameObject.SetActive(false);

        coach = new Coach(Root);
        Shop = new Shop(Root, main);
    }

    void Deliver(int i, Press p)
    {
        var o = tickets[i].order;
        int k = o == null ? -1 : G.Orders.IndexOf(o);
        var guest = o == null ? null : main.Valley.GuestOf(o);
        if (k < 0 || !G.Deliver(k)) { p.Refuse(); return; }
        Sound.Play("serve", 0.7f);
        if (guest) main.Valley.Burst(guest.transform.position + Vector3.up, new Color(1f, 0.6f, 0.7f), 18);
    }

    public void Bind(bool home)
    {
        shownEggs = G.R.eggs;
        nav.gameObject.SetActive(home);
        goal.gameObject.SetActive(!home);
        Shop.Open(0);
    }

    public void Pop(string text, Vector2 screen, Color color, int size)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(floats, screen, null, out var p);
        var t = Kit.Head(floats, text, size, Kit.CC, p.x, p.y, color, TextAnchor.MiddleCenter, 400f, true);
        t.gameObject.AddComponent<Float>().speed = new Vector2(Random.Range(-40f, 40f), 150f);
    }

    public void Toast(string icon, string head, string text)
    {
        if (waiting.Count < 4) waiting.Enqueue((icon, Loc.T(head), Loc.T(text)));
    }

    public void Say(string key, string name, string line, float seconds)
    {
        dialogue.gameObject.SetActive(true);
        speaker.sprite = Kit.Sprite("d_" + key);
        who.text = name;
        speech.text = Loc.T(line);
        talkUntil = Time.unscaledTime + seconds;
    }

    public void Hush() => talkUntil = 0f;

    public void Tick(float dt)
    {
        double e = G.R.eggs;
        shownEggs = System.Math.Abs(e - shownEggs) < System.Math.Max(2, e * 0.002) ? e : shownEggs + (e - shownEggs) * (1 - Mathf.Exp(-14f * dt));
        eggs.text = Options.N(shownEggs);
        rate.text = Loc.F("{0} a second", Options.N(G.PerSecond));
        berries.text = Options.N(G.P.berries);
        berries.transform.parent.GetComponentsInChildren<Image>()[2].enabled = berries.enabled = G.Home;

        Tickets();
        Gauge();
        Happenings();
        Buffs();
        coach.Tick(G, G.Now == Happening.None);
        if (!G.Home) goalText.text = $"{Options.N(G.R.laid)} / {Options.N(G.Goal)}     {Numbers.Time(G.R.seconds)}";

        if (G.Home)
        {
            if (Time.frameCount % 20 == 0) spend.enabled = G.CanSpend;
            double f = G.FossilBase;
            boomText.text = Loc.T(f >= 1 ? Loc.F("+{0} fossils", Options.N(f)) : "Still far away");
            double to = G.EggsForFossils(f + 1), from = f < 1 ? 0 : G.EggsForFossils(f);
            Kit.Level(boomFill, f < 1 ? (float)(System.Math.Log10(System.Math.Max(1, G.R.laid)) / 9.0) : (float)((G.R.laid - from) / System.Math.Max(1, to - from)));
            boom.GetComponent<Image>().sprite = Kit.Sprite(f >= 1 ? "btn_red" : "btn_grey");
        }

        while (waiting.Count > 0 && shown.Count < 2) ShowToast(waiting.Dequeue());
        for (int i = shown.Count - 1; i >= 0; i--)
            if (Time.unscaledTime > shown[i].until) { Object.Destroy(shown[i].root.gameObject); shown.RemoveAt(i); }
        for (int i = 0; i < shown.Count; i++)
        {
            var r = shown[i].root;
            r.anchoredPosition = Vector2.Lerp(r.anchoredPosition, new Vector2(0f, i * 92f + (dialogue.gameObject.activeSelf ? 136f : 0f)), 1f - Mathf.Exp(-12f * dt));
        }
        if (dialogue.gameObject.activeSelf && (Time.unscaledTime > talkUntil || !G.Home)) dialogue.gameObject.SetActive(false);
    }

    void ShowToast((string icon, string head, string text) t)
    {
        var r = Kit.Rect(toasts, "Toast", Kit.BC, 0f, -30f, 540f, 84f);
        var box = Kit.Box(r, "panel", Kit.CC, 0f, 0f, 540f, 84f);
        Kit.Icon(box.transform, t.icon, Kit.CL, 14f, 4f, 62f, t.icon.StartsWith("i_") && t.icon is not ("i_egg" or "i_golden") ? Theme.Amber : null);
        Kit.Head(box.transform, t.head, 24, Kit.TL, 90f, -13f, Theme.Cream, TextAnchor.UpperLeft, 430f);
        Kit.Label(box.transform, t.text, 20, Kit.TL, 90f, -43f, Theme.Mute, TextAnchor.UpperLeft, 430f);
        shown.Add((r, Time.unscaledTime + 3.2f));
    }

    void Tickets()
    {
        for (int i = 0; i < tickets.Length; i++)
        {
            var t = tickets[i];
            var o = i < G.Orders.Count ? G.Orders[i] : null;
            if (t.root.gameObject.activeSelf != (o != null)) t.root.gameObject.SetActive(o != null);
            if (o == null) { t.order = null; continue; }
            if (t.order != o)
            {
                t.order = o;
                var g = Content.Guests[o.guest];
                t.face.sprite = Kit.Sprite("d_" + g.Key + "0");
                t.name.text = Loc.T(g.Name);
                t.dish.sprite = Kit.Sprite("r_" + Content.Recipes[Mathf.Max(0, o.recipe)].Key);
            }
            bool can = G.R.eggs >= o.need;
            t.back.sprite = Kit.Sprite(can ? "card" : "card_off");
            t.need.text = Loc.F("Wants {0}", Options.N(o.need));
            t.need.color = can ? Theme.Cream : Theme.Red;
            t.pay.text = "+" + Options.N(o.pay);
            t.berry.enabled = t.gift.enabled = G.Home;
            t.gift.text = o.berries.ToString();
            float left = (float)(o.left / o.patience);
            t.time.sprite = Kit.Sprite(left > 0.5f ? "fill_green" : left > 0.22f ? "fill_amber" : "fill_rose");
            Kit.Level(t.time, left);
        }
    }

    void Gauge()
    {
        const float w = 514f;
        float lo = (float)G.ZoneLow, hi = (float)G.ZoneHigh, h = Mathf.Clamp01((float)G.Heat);
        zone.rectTransform.anchoredPosition = new Vector2(3f + lo * w, 0f);
        zone.rectTransform.sizeDelta = new Vector2((hi - lo) * w, 44f);
        needle.rectTransform.anchoredPosition = new Vector2(3f + h * w, 2f);
        Kit.Level(heat, h);
        bool gold = G.Golden;
        zone.color = new Color(1f, 1f, 1f, gold ? 0.95f : 0.5f);
        warm.text = Loc.T(G.Burning > 0 ? "Too hot! Let it cool" : gold ? "Just right! x2" : "");
        warm.color = G.Burning > 0 ? Theme.Red : Theme.Green;
        combo.text = Loc.T(G.Combo >= 5 ? $"x{G.Combo}" : "");
    }

    void Happenings()
    {
        bool on = G.Now != Happening.None;
        if (happening.gameObject.activeSelf != on) happening.gameObject.SetActive(on);
        if (G.Home == false && goal.gameObject.activeSelf == on) goal.gameObject.SetActive(!on);
        if (!on) return;
        var d = Content.Happenings[(int)G.Now - 1];
        hTitle.text = Loc.T(d.Name);
        bool ask = G.Now is Happening.Tortoise or Happening.BigOrder;
        hText.text = Loc.T(ask ? $"{d.Text}" : d.Text);
        hCount.text = Loc.T(G.HitsNeeded > 1 ? $"{G.Hits}/{G.HitsNeeded}" : ask ? Options.N(G.Offer) : "");
        hCount.color = ask && G.R.eggs < G.Offer ? Theme.Red : Theme.Cream;
        Kit.Level(hTime, (float)(G.HappeningLeft / G.HappeningTotal));
        hYes.gameObject.SetActive(ask);
        hNo.gameObject.SetActive(G.Now == Happening.Tortoise);
        if (ask) hYes.label.text = Loc.T(G.Now == Happening.BigOrder ? "Feed them" : "Pay it");
    }

    void Buffs()
    {
        string s = "";
        foreach (var b in G.Buffs) s += b.name + (int)b.left + "|";
        if (s == buffShape) return;
        buffShape = s;
        Kit.Wipe(buffRow);
        for (int i = 0; i < G.Buffs.Count; i++)
        {
            var b = G.Buffs[i];
            var p = Kit.Box(buffRow, "pill", Kit.TL, 0f, -150f - i * 58f, 270f, 52f);
            string k = b.valley != 1 && b.touch != 1 ? Loc.F("All x{0}", b.valley) : b.touch != 1 ? Loc.F("Taps x{0}", b.touch) : Loc.F("Valley x{0}", b.valley);
            Kit.Label(p.transform, $"{k}  {(int)b.left} s", 24, Kit.CC, 0f, 0f, b.valley < 1 ? Theme.Red : Theme.Amber, TextAnchor.MiddleCenter, 260f);
        }
    }
}
