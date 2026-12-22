using Boom.Core;
using UnityEngine;
using UnityEngine.UI;

/// One hint at a time. A step closes when the player has done it, not when a timer runs out.
public class Coach
{
    readonly struct Step
    {
        public readonly string text;
        public readonly System.Func<Game, bool> ready, done;
        public Step(string text, System.Func<Game, bool> ready, System.Func<Game, bool> done) { this.text = text; this.ready = ready; this.done = done; }
    }

    static double S(Game g, Stat s) => g.P.stats[(int)s];

    static readonly Step[] steps =
    {
        new("Tap the egg to collect eggs", g => true, g => S(g, Stat.Clicks) >= 8),
        new("Keep a steady beat. In the green, every tap is worth double", g => S(g, Stat.Clicks) >= 8, g => S(g, Stat.Perfect) >= 5 || S(g, Stat.Clicks) > 140),
        new("Buy a Stronger Tap on the right", g => g.R.eggs >= g.ClickCost(), g => g.R.click > 0),
        new("500 eggs bring your first dinosaur", g => g.R.eggs >= 60, g => S(g, Stat.Species) > 0),
        new("A guest is waiting on the left. Serve it and it pays more than it eats", g => g.Orders.Count > 0 && g.R.eggs >= g.Orders[0].need, g => S(g, Stat.Orders) > 0),
        new("Berries hire helpers. Look at the third tab", g => g.P.berries >= 1 && S(g, Stat.Orders) > 0, g => S(g, Stat.Helpers) > 0),
        new("The meteor is close. Press it to end the age and dig up fossils", g => g.FossilBase >= 3, g => g.P.impacts > 0),
    };

    readonly RectTransform root;
    readonly Text text;

    public Coach(Transform parent)
    {
        root = Kit.Box(parent, "panel", Kit.TC, 20f, -20f, 800f, 80f).rectTransform;
        text = Kit.Label(root, "", 26, Kit.CC, 0f, 0f, Theme.Cream, TextAnchor.MiddleCenter, 760f);
        root.gameObject.SetActive(false);
    }

    public void Tick(Game g, bool clear)
    {
        var p = g.P;
        while (p.tutorial < steps.Length && steps[p.tutorial].done(g)) p.tutorial++;
        bool on = clear && g.Home && p.tutorial < steps.Length && steps[p.tutorial].ready(g);
        if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
        if (!on) return;
        text.text = Loc.T(steps[p.tutorial].text);
        root.localScale = Vector3.one * (Options.Calm ? 1f : 1f + Mathf.Sin(Time.unscaledTime * 3f) * 0.012f);
    }
}
