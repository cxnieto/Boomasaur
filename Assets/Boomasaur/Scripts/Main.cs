using System.Collections;
using System.Collections.Generic;
using Boom.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class Main : MonoBehaviour
{
    public Game Town { get; private set; }
    public Game Game { get; private set; }
    public Valley Valley { get; private set; }
    public Hud Hud { get; private set; }
    public Screens Screens { get; private set; }
    public bool Busy { get; set; }
    public bool OnPad { get; private set; }

    bool playing, talking;
    float saveIn = 20f, shopIn, holdIn, propIn;
    double leftAt;
    int dailyDay;
    int herdShape = -1;
    readonly List<Loose> loose = new();

    sealed class Loose
    {
        public GameObject go;
        public string kind;
        public Vector3 vel;
        public float life, spin;
        public Dino dino;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!FindAnyObjectByType<Main>()) new GameObject("Main").AddComponent<Main>();
    }

    void Start()
    {
        Valley = Valley.Make();
        Load();
        Screens = new Screens(this);
        Hud = new Hud(this);
        ToTitle();
    }

    void Load()
    {
        Save.Load();
        Town = Game = new Game(Save.Profile, Save.Run, (uint)System.DateTime.UtcNow.Ticks | 1);
        Valley.Show(Town);
    }

    /// The language changed: labels are written once, so the interface is built again.
    public void Retell()
    {
        bool shown = Hud.Root.gameObject.activeSelf;
        Destroy(Hud.Root.gameObject);
        Hud = new Hud(this);
        Hud.Bind(Game.Home);
        Hud.Root.gameObject.SetActive(shown);
    }

    public void Fresh()
    {
        Load();
        Begin();
    }

    public void ToTitle()
    {
        if (Game != Town) Home();
        if (playing) Store();
        playing = false;
        leftAt = Time.realtimeSinceStartupAsDouble;
        ClearLoose();
        Hud.Root.gameObject.SetActive(false);
        Valley.Frame(-0.1f);
        Sound.Song("menu");
        Screens.Title();
    }

    public void Begin()
    {
        Screens.Close();
        playing = true;
        Hud.Root.gameObject.SetActive(true);
        Hud.Bind(true);
        Valley.Frame(0.115f);
        Sound.Song(Content.Eras[Town.P.era].Key);
        double away = leftAt > 0 && Save.SecondsAway < 30 ? Time.realtimeSinceStartupAsDouble - leftAt : Save.SecondsAway;
        leftAt = 0;
        double earned = Town.Away(away);
        if (away > 60 && earned >= 1) Screens.Away(System.Math.Min(away, Town.OfflineHours * 3600), earned);
        Story(Town.P.era);
    }

    void OnApplicationFocus(bool on)
    {
        if (on) Options.Apply();
        else if (playing) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 20; }
    }

    void OnApplicationPause(bool paused) { if (paused && playing) Store(); }
    void OnApplicationQuit() { if (playing) Store(); }

    public void Store()
    {
        Save.Run = Town.R;
        Save.Write();
    }

    public void Quit()
    {
        Store();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---- frame ------------------------------------------------------------------

    void Update()
    {
        var pad = Gamepad.current;
        var keys = Keyboard.current;
        var mouse = Mouse.current;
        if (pad != null && pad.wasUpdatedThisFrame && (pad.leftStick.ReadValue().sqrMagnitude > 0.2f || pad.dpad.ReadValue().sqrMagnitude > 0f || pad.buttonSouth.isPressed)) OnPad = true;
        if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 4f) OnPad = false;

        bool back = keys?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true, start = pad?.startButton.wasPressedThisFrame == true;
        if (Busy) return;
        if (Screens.Open)
        {
            Screens.Reach(keys, pad);
            if (back && Screens.OnBack != null) Screens.OnBack();
            if (!playing) return;
        }
        else if (playing && (back && pad?.buttonEast.wasPressedThisFrame != true || start)) Screens.Pause();
        if (!playing) return;

        float dt = Mathf.Min(Time.deltaTime, 0.25f);
        // the valley never stops, but a trial against the clock does
        if (Game != Town && Screens.Open) return;
        Game.Tick(dt);
        Notes();
        if (!Screens.Open) Control(keys, mouse, pad, dt);
        Props(dt);
        Hud.Tick(dt);

        if ((shopIn -= dt) <= 0f)
        {
            shopIn = 0.15f;
            Hud.Shop.Refresh();
            int shape = 17;
            foreach (int o in Game.R.own) shape = shape * 31 + (o < 5 ? o > 0 ? 1 : 0 : o < 10 ? 2 : o < 25 ? 3 : o < 50 ? 4 : o < 100 ? 5 : 6);
            foreach (int h in Game.P.helpers) shape = shape * 31 + (h > 0 ? 1 : 0);
            if (shape != herdShape) { bool first = herdShape == -1; herdShape = shape; Valley.Sync(first); }
        }
        if ((saveIn -= dt) <= 0f) { saveIn = 20f; Store(); }
#if UNITY_EDITOR
        Cheats(keys);
#endif
    }

    void Control(Keyboard keys, Mouse mouse, Gamepad pad, float dt)
    {
        if (keys != null)
        {
            if (keys.tabKey.wasPressedThisFrame) Hud.Shop.Next(keys.shiftKey.isPressed ? -1 : 1);
            if (keys.mKey.wasPressedThisFrame && Game.Home) OpenMap();
            if (keys.fKey.wasPressedThisFrame && Game.Home) Screens.Tree();
        }
        if (pad != null)
        {
            if (pad.rightShoulder.wasPressedThisFrame) Hud.Shop.Next(1);
            if (pad.leftShoulder.wasPressedThisFrame) Hud.Shop.Next(-1);
            if (pad.selectButton.wasPressedThisFrame && Game.Home) OpenMap();
            if (pad.buttonNorth.wasPressedThisFrame) GrabAny();
        }
        var middle = (Vector2)Valley.Cam.WorldToScreenPoint(Valley.Egg.position + Vector3.up * 1.6f);
        if (keys?.spaceKey.wasPressedThisFrame == true || pad?.buttonWest.wasPressedThisFrame == true) TapEgg(middle, false);
        bool over = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && !over) Point(mouse.position.ReadValue(), false);
        bool held = mouse?.leftButton.isPressed == true && !over || keys?.spaceKey.isPressed == true || pad?.buttonWest.isPressed == true;
        if (!held || !Options.Hold) { holdIn = 0.45f; return; }
        if ((holdIn -= dt) > 0f) return;
        holdIn = 0.21f;
        if (mouse?.leftButton.isPressed == true) Point(mouse.position.ReadValue(), true);
        else TapEgg(middle, true);
    }

    void Point(Vector2 at, bool held)
    {
        if (!Physics.Raycast(Valley.Cam.ScreenPointToRay(at), out var hit, 120f)) return;
        foreach (var l in loose)
            if (l.go && hit.transform.IsChildOf(l.go.transform)) { if (!held) Grab(l, at); return; }
        if (hit.transform.IsChildOf(Valley.Egg)) { TapEgg(at, held); return; }
        if (held) return;
        var d = hit.transform.GetComponentInParent<Dino>();
        if (!d) return;
        if (d == Valley.Pet) Game.Pat();
        d.Hop();
        d.Roar(0.5f);
        if (Game.Now == Happening.None) return;
    }

    void TapEgg(Vector2 at, bool held)
    {
        var t = Game.Touch(held);
        Valley.Tap(t);
        Sound.Play("tap" + Random.Range(0, 4), t.Golden ? 0.75f : 0.55f, 0.92f + Game.Combo * 0.002f + (t.Golden ? 0.12f : 0f));
        if (t.Lucky) { Sound.Play("lucky", 0.6f); Buzz(0.3f, 0.12f); }
        if (t.Value > 0) Hud.Pop("+" + Options.N(t.Value), at + Random.insideUnitCircle * 26f + Vector2.up * 30f, t.Lucky ? Theme.Amber : t.Golden ? Theme.Green : t.Burnt ? Theme.Mute : Theme.Cream, t.Lucky ? 62 : t.Golden ? 44 : 36);
        if (Game.Now is Happening.Geyser or Happening.Rockslide or Happening.Thieves or Happening.Hatchling && Game.P.tutorial > 0 && OnPad) GrabAny();
    }

    // ---- things that fall, run and fly ----------------------------------------------

    Loose Spawn(string kind, string prop, Vector3 at, float scale, float life)
    {
        var l = new Loose { kind = kind, life = life, go = Valley.Loose(prop, at, scale), spin = Random.Range(-90f, 90f) };
        var c = l.go.AddComponent<SphereCollider>();
        c.radius = 0.75f / scale * Mathf.Max(1f, scale);
        loose.Add(l);
        return l;
    }

    Loose Runner(string kind, string model, Vector3 at, Vector3 to, float life)
    {
        var d = Dino.Make(model, Valley.transform, at, 1.15f);
        d.home = to;
        d.mood = Dino.Mood.Panic;
        var l = new Loose { kind = kind, life = life, go = d.gameObject, dino = d };
        loose.Add(l);
        return l;
    }

    int Alive(string kind) { int n = 0; foreach (var l in loose) if (l.kind == kind) n++; return n; }

    void Props(float dt)
    {
        propIn -= dt;
        bool beat = propIn <= 0f;
        if (beat) propIn = 0.4f;
        float left = (float)Game.HappeningLeft;
        switch (Game.Now)
        {
            case Happening.BerryRain when beat:
            case Happening.BerryWind when beat:
                var b = Spawn("berry", "berry", Valley.At(Random.Range(-7f, 6f), Random.Range(-4f, 4f)) + Vector3.up * 8f, 0.9f, 5f);
                b.vel = Game.Now == Happening.BerryWind ? new Vector3(-2.4f, -1.6f, 0f) : Vector3.down * 3.4f;
                break;
            case Happening.Thieves when beat && Alive("thief") < Mathf.Min(4, Game.HitsNeeded - Game.Hits):
                var from = Valley.At(Random.value < 0.5f ? -9f : 9f, Random.Range(-4f, 2f));
                Runner("thief", "compy1", from, Valley.At(Random.Range(-1.5f, 1.5f), Random.Range(-2f, 0.5f)), left);
                break;
            case Happening.Hatchling when Alive("baby") == 0:
                int s = 0;
                for (int i = 0; i < Game.R.own.Length; i++) if (Game.R.own[i] > 0) s = i;
                Runner("baby", Content.Species[s].Key + "0", Valley.At(-3f, -3.5f), Valley.At(2f, -3.5f), left);
                break;
            case Happening.Geyser when Alive("rock") == 0:
                Spawn("rock", "lavarock", Valley.At(-2.6f, -4.4f) + Vector3.up * 0.1f, 1.7f, left);
                break;
            case Happening.Rockslide when Alive("rock") == 0:
                Spawn("rock", "rock1", Valley.At(-2.6f, -4.4f), 1.7f, left);
                break;
        }
        if (Game.GoldenLeft > 0 && Alive("golden") == 0)
        {
            var g = Spawn("golden", "egg", Valley.At(-8f, 1f) + Vector3.up * 4f, 0.8f, (float)Game.GoldenLeft);
            foreach (var r in g.go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Mats.Egg(true);
            Sound.Play("golden", 0.5f);
        }

        for (int i = loose.Count - 1; i >= 0; i--)
        {
            var l = loose[i];
            l.life -= dt;
            bool over = l.life <= 0f || !l.go || l.kind is "thief" && Game.Now != Happening.Thieves || l.kind is "baby" && Game.Now != Happening.Hatchling || l.kind is "rock" && Game.Now is not (Happening.Geyser or Happening.Rockslide) || l.kind is "golden" && Game.GoldenLeft <= 0;
            if (over) { Drop(l); continue; }
            if (l.dino) { if (l.kind == "baby") l.dino.home = Valley.At(Mathf.Sin(Time.time * 0.7f) * 5.5f, -3.2f + Mathf.Cos(Time.time * 1.1f)); continue; }
            var t = l.go.transform;
            if (l.kind == "golden")
            {
                float u = 1f - l.life / 13f;
                t.position = Valley.At(Mathf.Lerp(-7.5f, 6.5f, u), 0.5f) + Vector3.up * (3.6f + Mathf.Sin(Time.time * 2f) * 0.7f);
                t.Rotate(0f, 120f * dt, 0f);
                if (Time.frameCount % 9 == 0) Valley.Burst(t.position, new Color(1.6f, 1.2f, 0.4f), 2, 1f, 0.14f, 0.7f);
                continue;
            }
            t.position += l.vel * dt;
            t.Rotate(0f, l.spin * dt, 0f);
            if (l.kind == "berry" && t.position.y < Valley.Ground(t.position.x, t.position.z) + 0.1f) { l.vel = Vector3.zero; l.life = Mathf.Min(l.life, 1.4f); }
        }
    }

    void Drop(Loose l)
    {
        if (l.go) Destroy(l.go);
        loose.Remove(l);
    }

    void ClearLoose()
    {
        foreach (var l in loose) if (l.go) Destroy(l.go);
        loose.Clear();
        Valley.ClearLoose();
    }

    void GrabAny()
    {
        Loose best = null;
        foreach (var l in loose) if (best == null || l.kind == "golden") best = l;
        if (best != null) Grab(best, Valley.Cam.WorldToScreenPoint(best.go.transform.position));
    }

    void Grab(Loose l, Vector2 at)
    {
        var p = l.go.transform.position + Vector3.up * 0.4f;
        switch (l.kind)
        {
            case "golden":
                string got = Game.CatchGolden();
                if (got != null) { got = Loc.News(got); Hud.Pop(got, at, Theme.Amber, 46); Hud.Toast("i_golden", "Golden egg", got); }
                Sound.Play("lucky", 0.8f);
                Valley.Burst(p, new Color(2f, 1.4f, 0.4f), 40, 5f);
                Drop(l);
                break;
            case "berry":
                double v = Game.Catch();
                if (v > 0) Hud.Pop("+" + Options.N(v), at, Theme.Rose, 34);
                Sound.Play("splat", 0.5f);
                Valley.Burst(p, new Color(1f, 0.35f, 0.45f), 12);
                Drop(l);
                break;
            case "thief":
                Game.Hit();
                Hud.Pop(Loc.T("Shoo!"), at, Theme.Cream, 38);
                Sound.Play("v_shriek", 0.4f, 1.3f);
                Valley.Burst(p, new Color(0.9f, 0.85f, 0.7f), 14);
                Drop(l);
                break;
            case "baby":
                Game.Hit();
                l.dino.Hop();
                l.dino.Roar(0.4f);
                Hud.Pop($"{Game.Hits}/{Game.HitsNeeded}", at, Theme.Cream, 38);
                break;
            default:
                Game.Hit();
                Sound.Play("tap" + Random.Range(0, 4), 0.9f, 0.6f);
                Buzz(0.5f, 0.1f);
                l.go.transform.localScale *= 0.97f;
                Valley.Burst(p, new Color(0.85f, 0.7f, 0.6f), 9);
                Valley.Shake(0.05f);
                break;
        }
    }

    float buzz;

    public void Buzz(float force, float seconds)
    {
        if (!OnPad || !Options.Rumble || Gamepad.current is not { } g) return;
        g.SetMotorSpeeds(force * 0.5f, force);
        buzz = Time.unscaledTime + seconds;
    }

    void LateUpdate()
    {
        if (buzz <= 0f || Time.unscaledTime < buzz) return;
        buzz = 0f;
        Gamepad.current?.SetMotorSpeeds(0f, 0f);
    }

    void OnDisable() => Gamepad.current?.SetMotorSpeeds(0f, 0f);

    // ---- news -------------------------------------------------------------------------

    void Notes()
    {
        while (Game.Notes.Count > 0)
        {
            var n = Game.Notes.Dequeue();
            switch (n.Kind)
            {
                case NoteKind.Feat: Hud.Toast("i_trophy", n.Text, Content.Feats[n.Id].Text); Sound.Play("feat", 0.6f); break;
                case NoteKind.Sticker: Hud.Toast($"s_{n.Id:00}", n.Text, "A new keepsake for the museum"); Sound.Play("sticker", 0.7f); break;
                case NoteKind.Era: Hud.Toast("i_map", n.Text, "A new era is open. Look at the map."); Sound.Play("era", 0.8f); break;
                case NoteKind.Guest: Sound.Play("guest", 0.35f); break;
                case NoteKind.Served: if (n.Value > 0) Hud.Toast("berry", Loc.F("{0} is happy", Content.Guests[n.Id].Name), Loc.F("+{0:0} berries", n.Value)); break;
                case NoteKind.Burnt: Sound.Play("hiss", 0.8f); Valley.Burst(Valley.Egg.position + Vector3.up * 2.4f, new Color(0.8f, 0.8f, 0.85f, 0.7f), 30, 2.4f, 0.6f, 1.2f); break;
                case NoteKind.Happening: Sound.Play((Happening)n.Id == Happening.Thieves ? "v_shriek" : "open", 0.5f); break;
                case NoteKind.HappeningWon: if (n.Value > 0) Hud.Toast("i_star", Loc.F("{0}, done", Content.Happenings[n.Id - 1].Name), "+" + Options.N(n.Value)); Sound.Play("feat", 0.5f); break;
                case NoteKind.HappeningLost: if (n.Value > 0) Hud.Toast("i_warn", "They got away", Loc.F("-{0} eggs", Options.N(n.Value))); break;
                case NoteKind.Goal: Finished(); return;
            }
        }
    }

    void Finished()
    {
        // a daily that crosses midnight still belongs to the day it hatched
        int won = Game.Claim(dailyDay);
        Store();
        Screens.Result(Game, won);
    }

    public void Toast(string icon, string head, string text) => Hud.Toast(icon, head, text);
    public void Bought() { Sound.Play("buy", 0.5f, 0.95f, 0.08f); shopIn = 0f; }

    // ---- places -------------------------------------------------------------------------

    public void OpenTree() => Screens.Tree();
    public void OpenMap() => Screens.Map();
    public void OpenMuseum() => Screens.Museum(0);
    public void OpenFeats() => Screens.Feats();
    public void OpenPause() => Screens.Pause();
    public void YesHappening()
    {
        if (Game.R.eggs < Game.Offer) { Sound.Play("no", 0.5f); return; }
        if (Game.Now == Happening.BigOrder) Game.Hit();
        else if (Game.Accept() is { } said) Hud.Toast("d_turtle1", "The tortoise nods", Loc.News(said));
    }
    public void NoHappening() => Game.Decline();

    public void Travel(int era)
    {
        if (!Town.Travel(era)) return;
        ClearLoose();
        Valley.Show(Town);
        herdShape = -1;
        Sound.Song(Content.Eras[era].Key);
        Story(era);
    }

    public void AskStrike()
    {
        if (Game != Town) return;
        if (Town.FossilBase < 1) { Hud.Toast("meteor", "It is still far away", Loc.F("It gets here at {0} eggs in one age.", Options.N(1e9))); Sound.Play("no", 0.4f); return; }
        ClearLoose();
        Hud.Hush();
        Strike.Begin(this);
    }

    public void AfterStrike(bool struck)
    {
        Sound.Song(Content.Eras[Town.P.era].Key);
        herdShape = -1;
        Hud.Bind(true);
        if (struck) Screens.Tree();
    }

    public void StartTrial(int i) => Away(Game.ForTrial(Town.P, i));
    public void StartDaily() { dailyDay = Save.Today; Away(Game.ForDaily(Town.P, dailyDay)); }

    void Away(Game g)
    {
        if (!playing) Begin();
        if (Screens.Open) Screens.Close();
        Store();
        leftAt = Time.realtimeSinceStartupAsDouble;
        ClearLoose();
        Game = g;
        herdShape = -1;
        Valley.Show(g);
        Hud.Bind(false);
        Sound.Song("volcano");
    }

    void Home()
    {
        ClearLoose();
        Game = Town;
        Town.Touchup();
        Town.Away(Time.realtimeSinceStartupAsDouble - leftAt);
        herdShape = -1;
        Valley.Show(Town);
        Hud.Bind(true);
    }

    public void BackHome()
    {
        Screens.Close();
        Home();
        Sound.Song(Content.Eras[Town.P.era].Key);
    }

    // ---- talk ------------------------------------------------------------------------------

    static string NameOf(string key)
    {
        foreach (var h in Content.Helpers) if (h.Key == key) return h.Name;
        foreach (var g in Content.Guests) if (g.Key == key) return g.Name;
        return "";
    }

    public void Say(string key, string line) => Hud.Say(key + "1", NameOf(key), line, 5f);

    void Story(int era)
    {
        if (talking || Town.P.story[era]) return;
        Town.P.story[era] = true;
        StartCoroutine(Talk(Content.Story[era]));
    }

    IEnumerator Talk(string[] lines)
    {
        talking = true;
        while (Screens.Open) yield return null;
        yield return new WaitForSeconds(0.8f);
        foreach (string l in lines)
        {
            var w = l.Split('|');
            float seconds = 2.4f + w[1].Length * 0.055f;
            Hud.Say(w[0] + "1", NameOf(w[0]), w[1], seconds + 0.2f);
            Sound.Play("guest", 0.25f, 1.2f);
            yield return new WaitForSeconds(seconds);
        }
        talking = false;
    }

#if UNITY_EDITOR
    float speed = 1f;
    Bot bot;

    void Cheats(Keyboard k)
    {
        if (k == null) return;
        if (k.f5Key.wasPressedThisFrame) bot = bot == null ? new Bot() : null;
        if (k.f6Key.wasPressedThisFrame) { Town.R.eggs += 1e9; Town.R.laid += 1e9; Town.P.laid += 1e9; }
        if (k.f7Key.wasPressedThisFrame) Time.timeScale = speed = speed > 1f ? 1f : 4f;
        if (k.f8Key.wasPressedThisFrame) { Town.P.berries += 500; Town.P.fossils += 50; Town.P.laid = System.Math.Max(Town.P.laid, 1e19); for (int i = 0; i < 15; i++) Town.R.own[i] = System.Math.Max(Town.R.own[i], 10 + i * 5); Town.Touchup(); }
        if (k.f9Key.wasPressedThisFrame) Game.Begin((Happening)(1 + Random.Range(0, 10)));
        if (k.f10Key.wasPressedThisFrame) Game.GoldenLeft = 13;
        if (k.f12Key.wasPressedThisFrame) StartCoroutine(Tour());
        bot?.Play(Game, Time.deltaTime);
    }

    IEnumerator Tour()
    {
        System.IO.Directory.CreateDirectory("Shots");
        IEnumerator Shot(string n) { yield return new WaitForSecondsRealtime(1.2f); ScreenCapture.CaptureScreenshot($"Shots/{n}.png"); yield return null; yield return null; }
        for (int e = 0; e < 6; e++) { Town.P.laid = System.Math.Max(Town.P.laid, 1e19); Travel(e); Hud.Hush(); yield return Shot("era" + e); }
        for (int t = 0; t < 4; t++) { Hud.Shop.Open(t); yield return Shot("shop" + t); }
        var pages = new (string, System.Action)[] { ("map", Screens.Map), ("tree", () => Screens.Tree()), ("museum0", () => Screens.Museum(0)), ("museum1", () => Screens.Museum(1)), ("museum2", () => Screens.Museum(2)), ("feats", () => Screens.Feats(0)), ("numbers", () => Screens.Feats(1)), ("trials", () => Screens.Trials()), ("daily", () => Screens.Daily()), ("options", () => Screens.Settings(Screens.Close)), ("credits", () => Screens.Credits(Screens.Close)), ("pause", Screens.Pause), ("post", () => Screens.Posting(0)), ("away", () => Screens.Away(5000, 1e6)) };
        foreach (var (n, open) in pages) { open(); yield return Shot(n); }
        Screens.Close();
        Debug.Log("Tour done");
    }
#endif
}
