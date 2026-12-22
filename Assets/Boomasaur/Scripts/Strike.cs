using System.Collections;
using System.Collections.Generic;
using Boom.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// The end of an age: pick what sleeps in amber, aim, time the fall, and watch it land.
public class Strike : MonoBehaviour
{
    static readonly int Blast = Shader.PropertyToID("_BoomBlast"), Ring = Shader.PropertyToID("_BoomRing"), Ashes = Shader.PropertyToID("_BoomAsh");

    Main main;
    RectTransform ui;
    readonly List<int> amber = new();
    readonly HashSet<Dino> gone = new();
    readonly List<Spot> spots = new();
    readonly List<Transform> rings = new();
    Transform cursor;
    float power;
    bool cancel, go;

    Game G => main.Town;
    Valley V => main.Valley;

    public static void Begin(Main main)
    {
        var s = new GameObject("Strike").AddComponent<Strike>();
        s.main = main;
        s.StartCoroutine(s.Flow());
    }

    IEnumerator Flow()
    {
        main.Busy = true;
        main.Hud.Root.gameObject.SetActive(false);
        ui = Kit.Canvas("Strike UI", 20);
        V.Struck = true;
        V.Blur = 0f;
        Sound.Song("meteor");
        yield return Fly(new Vector3(0f, 19.5f, 17.5f), new Vector3(0f, 0f, -2.6f), 1.1f);

        yield return Amber();
        if (!cancel) yield return Aim();
        if (!cancel) yield return Timing();
        if (cancel)
        {
            yield return Fly(new Vector3(0f, 12.4f, 23.5f), new Vector3(0f, 0.7f, -1.2f), 0.6f);
            Finish(false);
            yield break;
        }
        yield return Fall();
        Finish(true);
    }

    void Finish(bool struck)
    {
        foreach (var r in rings) if (r) Destroy(r.gameObject);
        if (cursor) Destroy(cursor.gameObject);
        Shader.SetGlobalFloat(Ring, 0f);
        if (ui) Destroy(ui.gameObject);
        V.Struck = false;
        V.Frame(0.115f);
        main.Hud.Root.gameObject.SetActive(true);
        main.Busy = false;
        main.AfterStrike(struck);
        Destroy(gameObject);
    }

    IEnumerator Fly(Vector3 to, Vector3 at, float seconds)
    {
        var cam = V.Cam.transform;
        var from = cam.position;
        var turn = cam.rotation;
        var end = Quaternion.LookRotation(at - to);
        float shift = V.Cam.lensShift.x;
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            cam.SetPositionAndRotation(Vector3.Lerp(from, to, e), Quaternion.Slerp(turn, end, e));
            V.Cam.lensShift = new Vector2(Mathf.Lerp(shift, 0f, e), 0f);
            yield return null;
        }
        cam.SetPositionAndRotation(to, end);
    }

    RectTransform Title(string head, string text)
    {
        Kit.Wipe(ui);
        bool two = Loc.T(text).Contains("\n");
        var p = Kit.Plate(ui, Kit.TC, 0f, -20f, two ? 1360f : 960f, two ? 176f : 142f);
        Kit.Head(p, head, 50, Kit.TC, 0f, -14f, Theme.Amber, TextAnchor.UpperCenter, 900f);
        Kit.Label(p, text, 26, Kit.TC, 0f, -82f, Theme.Cream, TextAnchor.UpperCenter, two ? 1310f : 900f);
        return p;
    }

    IEnumerator Amber()
    {
        go = false;
        var own = new List<int>();
        for (int s = 0; s < Content.Species.Length; s++) if (G.R.own[s] > 0) own.Add(s);
        void Draw()
        {
            Title("Who sleeps in amber?", Loc.F("The meteor takes every egg, dinosaur and upgrade. You keep fossils, berries, helpers, recipes and museum.\nThe herd in amber wakes up at half size, up to 25. {0} of {1} chosen.", amber.Count, G.AmberSlots));
            var row = Kit.Rect(ui, "Row", Kit.BC, 0f, 190f, 1600f, 420f);
            for (int i = 0; i < own.Count; i++)
            {
                int s = own[i], per = Mathf.Min(8, own.Count);
                bool on = amber.Contains(s);
                float x = (i % 8 - (Mathf.Min(per, own.Count - i / 8 * 8) - 1) * 0.5f) * 192f;
                var c = Kit.Button(row, on ? "card_on" : "card", Kit.BC, x, i / 8 == 0 && own.Count > 8 ? 206f : 0f, 180f, 196f, () =>
                {
                    if (!amber.Remove(s)) { if (amber.Count >= G.AmberSlots) amber.RemoveAt(0); amber.Add(s); Sound.Play("sticker", 0.6f); }
                    Draw();
                });
                Kit.Icon(c.transform, $"d_{Content.Species[s].Key}{Game.Stage(G.R.own[s])}", Kit.TC, 0f, -8f, 128f);
                if (on) Kit.Icon(c.transform, "amber", Kit.TR, 8f, 8f, 60f);
                Kit.Label(c.transform, $"{G.R.own[s]}", 24, Kit.BC, 0f, 18f, on ? Theme.Dark : Theme.Cream, TextAnchor.LowerCenter, 170f);
            }
            var ok = Kit.Button(ui, "btn_red", Kit.BC, 130f, 48f, 360f, 104f, () => go = true, "Take aim", 38, "i_meteor");
            Kit.Button(ui, "btn_grey", Kit.BC, -210f, 48f, 260f, 104f, () => cancel = true, "Not yet", 32);
            if (main.OnPad) Kit.Focus(ok);
        }
        Draw();
        while (!go && !cancel) { if (Back()) cancel = true; yield return null; }
    }

    static bool Back() => Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.buttonEast.wasPressedThisFrame == true;

    Transform MakeRing(int i, bool ghost)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
        Destroy(q.GetComponent<Collider>());
        q.rotation = Quaternion.Euler(90f, 0f, 0f);
        q.localScale = Vector3.one * (float)G.CraterSize(i, 1) * 2f / 0.92f;
        q.GetComponent<Renderer>().sharedMaterial = Mats.Glow("ring", ghost ? new Color(2.2f, 1.6f, 0.7f, 1f) : new Color(2.6f, 0.7f, 0.35f, 1f));
        return q;
    }

    IEnumerator Aim()
    {
        go = false;
        spots.Clear();
        Title("Where does it land?", "One big rock and two splinters. Cover the biggest herds.");
        var foot = Kit.Plate(ui, Kit.BC, 0f, 40f, 960f, 136f);
        var read = Kit.Head(foot, "", 40, Kit.TC, 0f, -18f, Theme.Cream, TextAnchor.UpperCenter, 900f);
        Kit.Label(foot, main.OnPad ? "A  Place     X  Best spots     B  Undo" : "Click  Place     Space  Best spots     Right click  Undo", 24, Kit.BC, 0f, 26f, Theme.Mute, TextAnchor.LowerCenter, 900f);
        if (Options.AutoAim) spots.AddRange(G.BestAim());
        cursor = MakeRing(0, true);
        Vector3 at = Valley.At(0, 1.5);
        int drawn = -1;
        yield return null;
        while (spots.Count < Game.Craters)
        {
            var pad = Gamepad.current;
            var mouse = Mouse.current;
            if (main.OnPad && pad != null)
            {
                var v = pad.leftStick.ReadValue() * (Time.deltaTime * 9f);
                at += new Vector3(-v.x, 0f, -v.y);
            }
            else if (mouse != null)
            {
                var ray = V.Cam.ScreenPointToRay(mouse.position.ReadValue());
                if (new Plane(Vector3.up, Vector3.up * 0.2f).Raycast(ray, out float d)) at = ray.GetPoint(d);
            }
            at.x = Mathf.Clamp(at.x, -11f, 11f);
            at.z = Mathf.Clamp(at.z, -9f, 4f);
            var b = Valley.Back(at);
            cursor.position = new Vector3(at.x, Valley.Ground(at.x, at.z) + 0.35f, at.z);
            cursor.Rotate(0f, 0f, 30f * Time.deltaTime);

            spots.Add(new Spot(b.x, b.y));
            var see = G.Aim(spots, 1);
            spots.RemoveAt(spots.Count - 1);
            read.text = Loc.F("{0:0}% of the valley     +{1} fossils", see.Cover * 100, Options.N(see.Fossils));

            bool put = mouse?.leftButton.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true;
            bool undo = mouse?.rightButton.wasPressedThisFrame == true || Back();
            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true || pad?.buttonWest.wasPressedThisFrame == true)
            {
                spots.Clear();
                spots.AddRange(G.BestAim());
            }
            else if (put) { spots.Add(new Spot(b.x, b.y)); Sound.Play("tap0", 0.8f, 0.7f); }
            else if (undo)
            {
                if (spots.Count == 0) { cancel = true; yield break; }
                spots.RemoveAt(spots.Count - 1);
            }
            if (drawn != spots.Count) { drawn = spots.Count; Rings(); if (spots.Count < Game.Craters) cursor.localScale = Vector3.one * (float)G.CraterSize(spots.Count, 1) * 2f / 0.92f; }
            yield return null;
        }
        Rings();
        cursor.gameObject.SetActive(false);
    }

    void Rings()
    {
        foreach (var r in rings) Destroy(r.gameObject);
        rings.Clear();
        for (int i = 0; i < spots.Count; i++)
        {
            var r = MakeRing(i, false);
            var p = Valley.At(spots[i].X, spots[i].Y);
            r.position = p + Vector3.up * 0.35f;
            rings.Add(r);
        }
    }

    IEnumerator Timing()
    {
        Title("Now!", main.OnPad ? "Press A when the light is in the green." : "Click when the light is in the green.");
        var (back, fill) = Kit.Bar(ui, "fill_heat", Kit.BC, 0f, 150f, 900f, 58f);
        var z = Kit.Box(back.transform, "zone", Kit.CR, -3f, 0f, 70f, 62f);
        z.color = Theme.Green;
        var dot = Kit.Icon(back.transform, "meteor", Kit.CL, 0f, 0f, 92f);
        dot.rectTransform.pivot = Kit.CC;
        yield return null;
        for (float t = 0f; ; t += Time.deltaTime * (Options.Calm ? 0.55f : 0.85f))
        {
            power = Mathf.PingPong(t, 1f);
            power = Mathf.SmoothStep(0f, 1f, power);
            dot.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(30f, 865f, power), 0f);
            Kit.Level(fill, power * 0.92f);
            if (Mouse.current?.leftButton.wasPressedThisFrame == true || Keyboard.current?.spaceKey.wasPressedThisFrame == true || Gamepad.current?.buttonSouth.wasPressedThisFrame == true) break;
            yield return null;
        }
        if (power >= 0.93f) power = 1f;
        Sound.Play(power >= 1f ? "golden" : "tap2", 0.8f);
        Kit.Wipe(ui);
        yield return new WaitForSeconds(0.25f);
    }

    IEnumerator Fall()
    {
        var herds = new List<Dino>();
        foreach (var l in V.Herds.Values) herds.AddRange(l);
        foreach (var d in herds) { d.mood = Dino.Mood.Panic; if (Random.value < 0.4f) d.Roar(0.4f); }
        foreach (var h in V.Helpers) if (h) h.mood = Dino.Mood.Panic;
        V.Falling = true;
        Sound.Play("fall", 1f, 1f, 0f);
        StartCoroutine(Fly(new Vector3(0f, 9f, 25f), new Vector3(0f, 2.5f, -4f), 1.6f));

        var rocks = new List<(Transform t, Vector3 from, Vector3 to, float delay)>();
        for (int i = 0; i < spots.Count; i++)
        {
            var to = Valley.At(spots[i].X, spots[i].Y);
            var rock = V.Loose("meteor", to + new Vector3(-22f, 46f, -34f), i == 0 ? 2.1f : 1.0f).transform;
            foreach (var r in rock.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var trail = rock.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.5f;
            trail.startWidth = i == 0 ? 3.4f : 1.7f;
            trail.endWidth = 0f;
            trail.sharedMaterial = Mats.Glow("glow", new Color(4f, 1.7f, 0.6f, 1f));
            rocks.Add((rock, rock.position, to, i * 0.35f));
        }
        const float fall = 2.1f;
        var landed = new bool[rocks.Count];
        float clock = 0f;
        Vector3 centre = rocks[0].to;
        for (; clock < fall + 0.35f * rocks.Count + 2.4f; clock += Time.deltaTime)
        {
            for (int i = 0; i < rocks.Count; i++)
            {
                float u = Mathf.Clamp01((clock - rocks[i].delay) / fall);
                u *= u;
                if (!landed[i])
                {
                    rocks[i].t.position = Vector3.Lerp(rocks[i].from, rocks[i].to, u);
                    rocks[i].t.Rotate(140f * Time.deltaTime, 90f * Time.deltaTime, 0f);
                }
                if (u < 1f || landed[i]) continue;
                landed[i] = true;
                rocks[i].t.gameObject.SetActive(false);
                rings[i].gameObject.SetActive(false);
                Land(rocks[i].to, (float)G.CraterSize(i, power), i == 0, herds);
                if (i == 0) { centre = rocks[0].to; StartCoroutine(Wave(centre, herds)); }
            }
            if (landed[0]) V.Cam.transform.position += Random.insideUnitSphere * (Options.Calm ? 0f : 0.28f * Mathf.Exp(-(clock - fall) * 1.6f));
            yield return null;
        }

        var white = Kit.Shade(ui, 1f);
        white.color = new Color(1f, 0.96f, 0.88f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { white.color = new Color(1f, 0.96f, 0.88f, t); yield return null; }
        white.color = new Color(1f, 0.96f, 0.88f, 1f);

        var had = (int[])main.Town.P.bones.Clone();
        var hit = main.Town.Strike(spots, power, amber);
        Save.Run = main.Town.R;
        Save.Write();
        StopAllWaves();
        V.ClearLoose();
        V.Show(main.Town);
        foreach (var r in rings) Destroy(r.gameObject);
        rings.Clear();
        yield return Tally(hit, had);
        for (float t = 1f; t > 0f; t -= Time.deltaTime / 0.8f) { if (white) white.color = new Color(1f, 0.96f, 0.88f, t); yield return null; }
    }

    void StopAllWaves()
    {
        V.Dim(0f);
        V.Falling = false;
        Shader.SetGlobalFloat(Ring, 0f);
        Shader.SetGlobalFloat(Ashes, 0f);
    }

    void Land(Vector3 at, float size, bool big, List<Dino> herds)
    {
        Sound.Play("boom", big ? 1f : 0.55f, big ? 1f : 1.35f, 0.02f);
        if (!Options.Calm) V.Flash(big ? 1.5f : 0.7f);
        StartCoroutine(Settle());
        V.Burst(at + Vector3.up, new Color(3f, 1.3f, 0.5f), big ? 120 : 50, big ? 17f : 10f, big ? 1.3f : 0.7f, 1.6f);
        V.Burst(at, new Color(0.9f, 0.6f, 0.4f, 0.6f), big ? 60 : 24, 7f, 2.2f, 1.9f);
        if (Gamepad.current != null && Options.Rumble) StartCoroutine(Rumble(big ? 0.8f : 0.4f));
        foreach (var d in herds)
        {
            if (!d) continue;
            var away = d.transform.position - at;
            away.y = 0f;
            if (away.magnitude > size || !gone.Add(d)) continue;
            d.Burn();
            StartCoroutine(Tumble(d.transform, away.normalized * 13f + Vector3.up * 11f));
        }
    }

    IEnumerator Settle()
    {
        for (float v = 1.5f; v > 0f; v -= Time.deltaTime * 2.6f) { if (!Options.Calm) V.Flash(v); yield return null; }
        V.Flash(0f);
    }

    static IEnumerator Rumble(float s)
    {
        Gamepad.current.SetMotorSpeeds(s, s);
        yield return new WaitForSeconds(0.5f);
        Gamepad.current?.SetMotorSpeeds(0f, 0f);
    }

    static IEnumerator Tumble(Transform t, Vector3 v)
    {
        var spin = Random.insideUnitSphere * 420f;
        for (float s = 0f; s < 3f && t; s += Time.deltaTime)
        {
            v += Vector3.down * (17f * Time.deltaTime);
            t.position += v * Time.deltaTime;
            t.Rotate(spin * Time.deltaTime, Space.World);
            yield return null;
        }
    }

    /// The wave leaves nothing behind it but the egg.
    IEnumerator Wave(Vector3 at, List<Dino> herds)
    {
        Shader.SetGlobalVector(Blast, at);
        for (float r = 0.1f; r < 34f; r += Time.deltaTime * 15f)
        {
            Shader.SetGlobalFloat(Ring, r);
            Shader.SetGlobalFloat(Ashes, r);
            V.Dim(Mathf.Clamp01(r / 20f));
            foreach (var d in herds)
            {
                if (!d) continue;
                var away = d.transform.position - at;
                away.y = 0f;
                if (away.magnitude > r || !gone.Add(d)) continue;
                d.Burn();
                StartCoroutine(Tumble(d.transform, away.normalized * Random.Range(7f, 11f) + Vector3.up * Random.Range(6f, 10f)));
            }
            yield return null;
        }
        Shader.SetGlobalFloat(Ring, 0f);
    }

    IEnumerator Tally(Impact hit, int[] had)
    {
        var p = Kit.Fill(ui, "Tally");
        Kit.Head(p, "The age is over", 72, Kit.TC, 0f, -120f, Theme.Rust, TextAnchor.UpperCenter, 1400f);
        Kit.Label(p, Loc.F("Direct hit on {0:0}% of the valley", hit.Cover * 100) + (hit.Perfect ? Loc.T(", with perfect timing") : ""), 32, Kit.TC, 0f, -216f, Theme.Dark, TextAnchor.UpperCenter, 1200f);
        Kit.Icon(p, "fossil", Kit.CC, 0f, 150f, 210f);
        var n = Kit.Head(p, "0", 130, Kit.CC, 0f, 0f, Theme.Dark, TextAnchor.MiddleCenter, 1400f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f)
        {
            n.text = Loc.T("+" + Options.N(System.Math.Floor(hit.Fossils * Mathf.SmoothStep(0f, 1f, t))));
            if (Time.frameCount % 5 == 0) Sound.Play("tap3", 0.25f, 1f + t);
            yield return null;
        }
        n.text = Loc.F("+{0} fossils", Options.N(hit.Fossils));
        var bones = new List<int>();
        for (int s = 0; s < had.Length; s++) if (main.Town.P.bones[s] > had[s]) bones.Add(s);
        if (bones.Count > 0)
        {
            Kit.Label(p, "Bones for the museum", 28, Kit.CC, 0f, -120f, Theme.Rust, TextAnchor.MiddleCenter);
            for (int i = 0; i < bones.Count; i++)
            {
                Kit.Icon(p, $"d_{Content.Species[bones[i]].Key}1", Kit.CC, (i - (bones.Count - 1) * 0.5f) * 104f, -200f, 100f);
                Kit.Label(p, $"{main.Town.P.bones[bones[i]]}/{Game.BonesNeeded}", 22, Kit.CC, (i - (bones.Count - 1) * 0.5f) * 104f, -262f, Theme.Dark, TextAnchor.MiddleCenter, 100f);
                Sound.Play("sticker", 0.5f, 1f + i * 0.05f);
                yield return new WaitForSeconds(0.07f);
            }
        }
        go = false;
        var ok = Kit.Button(p, "btn_amber", Kit.BC, 0f, 80f, 440f, 110f, () => go = true, "Begin again", 40);
        if (main.OnPad) Kit.Focus(ok);
        while (!go) yield return null;
        Destroy(p.gameObject);
    }
}
