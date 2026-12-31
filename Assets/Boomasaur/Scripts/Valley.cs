using System.Collections.Generic;
using Boom.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// The island: ground, plants, egg, herds, helpers and guests. It only shows what the rules say.
public class Valley : MonoBehaviour
{
    sealed class Look
    {
        public Color low, mid, high, sun, fog;
        public float stars, power;
        public string[] rim, small;
        public int count;
        public string song;
    }

    static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.magenta;

    static readonly Look[] looks =
    {
        new() { low = Hex("ffd9a0"), mid = Hex("f2a56b"), high = Hex("5fa7c9"), sun = new Color(1f, 0.88f, 0.68f), power = 1.45f, count = 190, rim = "cycad mesa cycad arch cycad rock1 mesa cycad bones cycad".Split(), small = "stones_red drygrass drygrass drygrass tuft rock2 drygrass".Split() },
        new() { low = Hex("dff2c8"), mid = Hex("8fd0c0"), high = Hex("4a9ac4"), sun = new Color(1f, 0.96f, 0.84f), power = 1.4f, count = 300, rim = "palm fern1 palm2 palm fern1 rock1 palm2 palm log bush".Split(), small = "grass bloom grass fern2 tuft grass bush stones_moss grass reeds bloom tuft".Split() },
        new() { low = Hex("ffe3c2"), mid = Hex("8fd6e6"), high = Hex("3f8fd0"), sun = new Color(1f, 0.94f, 0.82f), power = 1.5f, count = 240, rim = "palm2 bigbloom palm shell palm2 bigbloom palm rock1 shell log".Split(), small = "grass bloom beachset fern2 reeds bloom grass beachset".Split() },
        new() { low = Hex("ff9a5c"), mid = Hex("a8435a"), high = Hex("3a2348"), sun = new Color(1f, 0.7f, 0.5f), power = 1.3f, stars = 0.3f, count = 170, rim = "burnt lavarock burnt lavarock burnt lavarock volcano burnt bones burnt".Split(), small = "stones_dark sprout stones_dark drygrass".Split() },
        new() { low = Hex("f4e6f2"), mid = Hex("b9d6f0"), high = Hex("6a93cf"), sun = new Color(1f, 0.95f, 0.92f), power = 1.15f, count = 170, rim = "pine ice pine pine ice rock1 pine pine bones pine".Split(), small = "stones_snow snowtuft shards snowtuft snowtuft".Split() },
        new() { low = Hex("8fe0c8"), mid = Hex("4a5fa8"), high = Hex("1f1b48"), sun = new Color(0.8f, 0.9f, 1f), power = 1.05f, stars = 1f, count = 200, rim = "crystal shroom crystal lavarock crystal shroom crystal rock1 shroom crystal".Split(), small = "sprout tuft shroom stones_dark sprout tuft".Split() },
    };

    static readonly Vector2[] rimSpots = { new(-11.6f, -1.6f), new(11.7f, -1.4f), new(-12.2f, 2.6f), new(12.3f, 2.5f), new(-11f, 7.4f), new(11f, 7.6f), new(-6.6f, 9f), new(6.6f, 9.1f), new(-8.8f, 6.2f), new(2.6f, 9.8f) };
    static readonly Vector2[] helperSpots = { new(-1.8f, -2.9f), new(1.9f, -3f), new(-4.6f, -3.4f), new(4.9f, -3.3f), new(-7.4f, -2f), new(7.6f, -2.2f), new(-2.1f, 1.9f), new(2.1f, 3.4f), new(-9.4f, 1.2f), new(9.8f, 0.4f), new(0.4f, 5.2f), new(-3.6f, 7.4f) };
    public static readonly Vector2 Counter = new(6.6f, -4.2f);
    static readonly Vector2[] queue = { new(5.2f, -5.3f), new(7f, -5.7f), new(8.6f, -4.9f) };

    static Valley me;
    static Collider ground;

    public Transform Egg { get; private set; }
    public Camera Cam { get; private set; }
    public readonly Dictionary<int, List<Dino>> Herds = new();
    public readonly Dino[] Helpers = new Dino[Content.Helpers.Length];
    public Dino Pet { get; private set; }

    readonly Dino[] guests = new Dino[Game.OrderSlots];
    readonly Order[] served = new Order[Game.OrderSlots];
    readonly List<GameObject> loose = new();
    Transform scenery, life;
    Material eggMat, sky;
    Light sun;
    Volume volume;
    DepthOfField focus;
    float squash, crack, shake, eggSpin;
    int era = -1;
    Game game;
    Vector3 camHome, camLook;

    // the art was laid out with x to the right and y away from the camera
    public static Vector3 At(double x, double y)
    {
        var p = new Vector3(-(float)x, 0f, -(float)y);
        p.y = Ground(p.x, p.z);
        return p;
    }

    public static Vector2 Back(Vector3 p) => new(-p.x, -p.z);

    public static float Ground(float x, float z)
        => ground && ground.Raycast(new Ray(new Vector3(x, 30f, z), Vector3.down), out var hit, 60f) ? hit.point.y : 0f;

    public static Valley Make()
    {
        me = new GameObject("Valley").AddComponent<Valley>();
        me.Build();
        return me;
    }

    void Build()
    {
        Cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        Cam.gameObject.AddComponent<AudioListener>();
        Cam.fieldOfView = 31f;
        Cam.farClipPlane = 200f;
        Cam.clearFlags = CameraClearFlags.Skybox;
        var extra = Cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        extra.renderPostProcessing = true;
        extra.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        camHome = new Vector3(0f, 12.4f, 23.5f);
        camLook = new Vector3(0f, 0.7f, -1.2f);
        Frame(0f);

        sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sun.transform.rotation = Quaternion.Euler(46f, 150f, 0f);
        RenderSettings.sun = sun;
        QualitySettings.shadowDistance = 60f;

        sky = new Material(Resources.Load<Material>("Tex/Sky"));
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 26f;
        RenderSettings.fogEndDistance = 75f;

        volume = new GameObject("Grade").AddComponent<Volume>();
        volume.isGlobal = true;
        var p = volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = p.Add<Bloom>(true);
        bloom.threshold.value = 1.05f;
        bloom.intensity.value = 0.7f;
        bloom.scatter.value = 0.65f;
        p.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral;
        var color = p.Add<ColorAdjustments>(true);
        color.contrast.value = 9f;
        color.saturation.value = 11f;
        color.postExposure.value = 0.12f;
        color.colorFilter.value = Color.white;
        var vig = p.Add<Vignette>(true);
        vig.intensity.value = 0.22f;
        vig.smoothness.value = 0.6f;
        focus = p.Add<DepthOfField>(true);
        focus.mode.value = DepthOfFieldMode.Bokeh;
        focus.focusDistance.value = 25f;
        focus.focalLength.value = 62f;
        focus.aperture.value = 3.4f;

        Shader.SetGlobalFloat("_BoomRing", 0f);
        Shader.SetGlobalFloat("_BoomAsh", 0f);
        life = new GameObject("Life").transform;
        life.SetParent(transform, false);
    }

    public void Frame(float shift)
    {
        Cam.transform.position = camHome;
        Cam.transform.LookAt(camLook);
        Cam.lensShift = new Vector2(shift, 0f);
        Cam.usePhysicalProperties = true;
        Cam.fieldOfView = 31f;
    }

    static GameObject Prop(string name, Transform parent, Vector3 at, float scale, float turn)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        root.transform.localScale = Vector3.one * scale;
        var prefab = Resources.Load<GameObject>("Env/" + name);
        if (!prefab) { Debug.LogError("Missing prop " + name); return root; }
        var go = Instantiate(prefab, root.transform);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Mats.Flora(name);
        return root;
    }

    public void Show(Game g)
    {
        game = g;
        if (era != g.P.era || !scenery) Landscape(g.P.era);
        foreach (var l in Herds.Values) foreach (var d in l) Destroy(d.gameObject);
        Herds.Clear();
        for (int i = 0; i < guests.Length; i++) Dismiss(i);
        for (int i = 0; i < Helpers.Length; i++) if (Helpers[i]) { Destroy(Helpers[i].gameObject); Helpers[i] = null; }
        Sync(true);
    }

    void Landscape(int index)
    {
        era = index;
        var l = looks[index];
        if (scenery) Destroy(scenery.gameObject);
        scenery = new GameObject("Scenery").transform;
        scenery.SetParent(transform, false);
        string key = Content.Eras[index].Key;
        var land = Prop("land_" + key, scenery, new Vector3(0f, 0f, -2.2f), 1f, 0f);
        var mf = land.GetComponentInChildren<MeshFilter>();
        var col = mf.gameObject.AddComponent<MeshCollider>();
        col.sharedMesh = mf.sharedMesh;
        ground = col;
        Physics.SyncTransforms();

        sky.SetColor("_Low", l.low);
        sky.SetColor("_Mid", l.mid);
        sky.SetColor("_High", l.high);
        sky.SetFloat("_Stars", l.stars);
        sun.color = l.sun;
        sun.intensity = l.power;
        RenderSettings.fogColor = Color.Lerp(l.low, l.mid, 0.4f);
        RenderSettings.ambientSkyColor = Color.Lerp(l.high, Color.white, 0.35f) * 0.85f;
        RenderSettings.ambientEquatorColor = Color.Lerp(l.mid, Color.white, 0.25f) * 0.7f;
        RenderSettings.ambientGroundColor = Color.Lerp(l.low, Color.gray, 0.5f) * 0.45f;

        var r = new System.Random(6 + index);
        float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
        for (int i = 0; i < rimSpots.Length; i++)
            Prop(l.rim[i], scenery, At(rimSpots[i].x, rimSpots[i].y) + Vector3.down * 0.05f, l.rim[i] == "volcano" ? 1f : 1.35f, R(-40f, 40f));
        for (int i = 0; i < (Options.Light ? l.count / 3 : l.count); i++)
        {
            float x = R(-12f, 12f), y = R(-6.2f, 10.2f);
            if (x * x / 169f + (y - 2.2f) * (y - 2.2f) / 100f > 0.86f || x * x + y * y < 4.6f || (x - Counter.x) * (x - Counter.x) + (y - Counter.y) * (y - Counter.y) < 3f) continue;
            Prop(l.small[r.Next(l.small.Length)], scenery, At(x, y) + Vector3.down * 0.02f, R(0.7f, 1.25f), R(0f, 360f));
        }
        Prop("far_" + key, scenery, Vector3.zero, 1f, 0f);
        Prop("nest", scenery, At(0f, -0.3f), 1.05f, 0f);
        var stump = At(Counter.x, Counter.y);
        Prop("stump", scenery, stump, 0.8f, 20f);
        Prop("berry", scenery, stump + Vector3.up * 0.52f, 0.9f, 0f);
        for (int i = 0; i < 9; i++) Prop("cloud", scenery, new Vector3(-40f + i * 10f, -1.5f - i % 3 * 3.2f, -26f - i % 4 * 7f), 2.2f + i % 3, 0f).AddComponent<Drift>();

        if (Egg) Destroy(Egg.gameObject);
        Egg = new GameObject("Egg").transform;
        Egg.SetParent(transform, false);
        Egg.position = At(0f, -0.3f);
        var shell = Instantiate(Resources.Load<GameObject>("Env/egg"), Egg);
        shell.transform.localScale *= 1.75f;
        shell.transform.Rotate(Vector3.up, 180f, Space.World);
        eggMat = new Material(Mats.Egg(false));
        foreach (var x in shell.GetComponentsInChildren<Renderer>()) x.sharedMaterial = eggMat;
        var c = Egg.gameObject.AddComponent<CapsuleCollider>();
        c.center = Vector3.up * 1.3f;
        c.height = 2.8f;
        c.radius = 1.05f;
        if (Pet) Destroy(Pet.gameObject);
        Pet = Dino.Make("compy0", life, At(-1.2f, -3.6f), 1.1f);
        Pet.home = At(0f, -3.9f);
    }

    static int Heads(int own) => own <= 0 ? 0 : own < 5 || Options.Light ? 1 : own < 25 ? 2 : own < 100 ? 3 : 4;

    // the nest, the counter with its queue and the helpers stay where they are; everybody else makes room
    void Arrange(bool quiet)
    {
        var at = new List<Vector3> { new(0f, -0.3f, 1.7f), new(Counter.x, Counter.y, 1.3f) };
        foreach (var q in queue) at.Add(new Vector3(q.x, q.y, 0.7f));
        foreach (var h in Helpers) if (h) { var b = Back(h.home); at.Add(new Vector3(b.x, b.y, h.space)); }
        int still = at.Count;
        var herd = new List<Dino>();
        foreach (var l in Herds.Values) foreach (var d in l) if (!d.Flies) { herd.Add(d); var b = Back(d.anchor); at.Add(new Vector3(b.x, b.y, d.space)); }
        double[] x = new double[at.Count], y = new double[at.Count], r = new double[at.Count];
        for (int i = 0; i < at.Count; i++) (x[i], y[i], r[i]) = (at[i].x, at[i].y, at[i].z);
        Spread.Settle(x, y, r, still);
        for (int i = 0; i < herd.Count; i++) herd[i].Settle(At(x[still + i], y[still + i]), quiet);
    }

    public void Sync(bool quiet = false)
    {
        bool moved = quiet;
        for (int s = 0; s < Content.Species.Length; s++)
        {
            int own = game.R.own[s], want = Heads(own), stage = Game.Stage(own);
            if (!Herds.TryGetValue(s, out var herd)) Herds[s] = herd = new List<Dino>();
            string lead = Content.Species[s].Key + stage;
            if (herd.Count > 0 && (want == 0 || herd[0].name != lead))
            {
                foreach (var d in herd) Destroy(d.gameObject);
                herd.Clear();
            }
            while (herd.Count < want)
            {
                int n = herd.Count;
                float a = n * 2.3f + s;
                double x = Content.Species[s].X + (n == 0 ? 0 : System.Math.Cos(a) * 1.35), y = Content.Species[s].Y + (n == 0 ? 0 : System.Math.Sin(a) * 1.0 - 0.35);
                var d = Dino.Make(Content.Species[s].Key + (n == 0 ? stage : 0), life, At(x, y), n == 0 ? 0.82f : 0.9f);
                if (n == 0) d.name = lead;
                if (d.key == "ptera") d.lift = n == 0 ? 2.3f : 1.6f + n * 0.4f;
                d.transform.rotation = Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f);
                herd.Add(d);
                moved = true;
                if (!quiet) { d.Hop(); d.Roar(0.35f); Burst(d.transform.position + Vector3.up * d.height * 0.5f, new Color(1f, 0.85f, 0.5f), 14); }
            }
        }
        for (int i = 0; i < Helpers.Length; i++)
        {
            bool on = game.Home && game.P.helpers[i] > 0;
            if (on == (bool)Helpers[i]) continue;
            if (!on) { Destroy(Helpers[i].gameObject); Helpers[i] = null; continue; }
            Helpers[i] = Dino.Make(Content.Helpers[i].Key + "1", life, At(helperSpots[i].x, helperSpots[i].y), 0.8f);
            if (!quiet) Helpers[i].Hop();
        }
        for (int i = 0; i < Helpers.Length; i++)
            if (Helpers[i]) { var post = Post(i); moved |= Helpers[i].home != post; Helpers[i].home = post; }
        if (moved) Arrange(quiet);
    }

    Vector3 Post(int helper)
    {
        int p = game.P.posts[helper];
        if (p < 0) return At(helperSpots[helper].x, helperSpots[helper].y);
        if (p == Content.Touch) return At(-1.7f, -2.4f);
        if (p == Content.Counter) return At(Counter.x + 0.8f, Counter.y + 1.1f);
        var s = Content.Species[p];
        return At(s.X + (s.X < 0 ? 1.3 : -1.3), s.Y - 0.9);
    }

    void Dismiss(int i)
    {
        if (guests[i]) Destroy(guests[i].gameObject);
        guests[i] = null;
        served[i] = null;
    }

    void Guests()
    {
        for (int i = 0; i < guests.Length; i++)
            if (served[i] != null && !game.Orders.Contains(served[i])) Dismiss(i);
        foreach (var o in game.Orders)
        {
            if (System.Array.IndexOf(served, o) >= 0) continue;
            int slot = System.Array.IndexOf(served, null);
            if (slot < 0) break;
            served[slot] = o;
            var at = At(queue[slot].x, queue[slot].y);
            guests[slot] = Dino.Make(Content.Guests[o.guest].Key + "0", life, at, 1.25f);
            guests[slot].mood = Dino.Mood.Stay;
            guests[slot].look = Cam.transform;
            guests[slot].Hop();
            if (guests[slot].key == "ptera") guests[slot].lift = 0.6f;
        }
    }

    public Dino GuestOf(Order o)
    {
        int i = System.Array.IndexOf(served, o);
        return i < 0 ? null : guests[i];
    }

    public void Tap(Tap t)
    {
        squash = 1f;
        crack = Mathf.Repeat(crack + 0.045f, 1.15f);
        if (crack < 0.045f)
        {
            Burst(Egg.position + Vector3.up * 1.6f, new Color(1f, 0.95f, 0.85f), 26);
            Sound.Play("crack", 0.7f);
        }
        if (t.Lucky) Burst(Egg.position + Vector3.up * 2f, new Color(1f, 0.8f, 0.25f), 20);
        eggSpin = Random.Range(-7f, 7f);
        if (!Options.Calm && t.Lucky) shake = Mathf.Max(shake, 0.12f);
    }

    public void Shake(float s) { if (!Options.Calm) shake = Mathf.Max(shake, s); }

    void Update()
    {
        if (game == null) return;
        Guests();
        float dt = Time.deltaTime;
        squash = Mathf.MoveTowards(squash, 0f, dt * 4.5f);
        float q = Mathf.Sin(squash * Mathf.PI * 1.5f) * squash * 0.1f;
        Egg.localScale = new Vector3(1f + q * 0.6f, 1f - q, 1f + q * 0.6f);
        Egg.rotation = Quaternion.Euler(eggSpin * squash, 0f, eggSpin * squash * 0.6f);
        eggMat.SetFloat("_Crack", crack);
        eggMat.SetFloat("_Heat", (float)game.Heat * (game.Burning > 0 ? 1.2f : 1f));
        double next = game.Home ? System.Math.Log10(System.Math.Max(1, game.R.laid)) / 14.0 : 0.15;
        sky.SetFloat("_Near", Mathf.Lerp(sky.GetFloat("_Near"), Falling ? 0f : Mathf.Clamp01((float)next), Falling ? dt * 5f : dt));
        shake = Mathf.MoveTowards(shake, 0f, dt * 0.9f);
        if (!Struck)
        {
            var wobble = shake > 0f ? Random.insideUnitSphere * shake : Vector3.zero;
            float drift = Options.Calm ? 0f : Mathf.Sin(Time.time * 0.13f) * 0.5f;
            Cam.transform.position = camHome + wobble + Vector3.right * drift;
            Cam.transform.LookAt(camLook + wobble * 0.5f);
        }
    }

    public bool Struck, Falling;

    /// 0 is the era's own light, 1 is the sky full of ash.
    public void Dim(float k)
    {
        var l = looks[era];
        sun.intensity = l.power * (1f - 0.55f * k);
        sun.color = Color.Lerp(l.sun, new Color(1f, 0.5f, 0.28f), k);
        RenderSettings.fogColor = Color.Lerp(Color.Lerp(l.low, l.mid, 0.4f), new Color(0.42f, 0.13f, 0.08f), k);
    }

    public float Blur { set { focus.active = value > 0f && !Options.Light; focus.focusDistance.value = value > 0f ? 4f : 25f; } }
    public void Flash(float v) { volume.profile.TryGet(out ColorAdjustments c); c.postExposure.value = 0.12f + v; }

    public GameObject Loose(string prop, Vector3 at, float scale)
    {
        var g = Prop(prop, transform, at, scale, Random.Range(0f, 360f));
        loose.Add(g);
        return g;
    }

    public void ClearLoose()
    {
        foreach (var g in loose) if (g) Destroy(g);
        loose.Clear();
    }

    public void Burst(Vector3 at, Color color, int count, float speed = 3.4f, float size = 0.16f, float life_ = 0.8f)
    {
        var go = new GameObject("Burst");
        go.transform.position = at;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main;
        m.duration = 0.2f;
        m.loop = false;
        m.startLifetime = new ParticleSystem.MinMaxCurve(life_ * 0.6f, life_);
        m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        m.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        m.startColor = color;
        m.gravityModifier = 0.8f;
        m.stopAction = ParticleSystemStopAction.Destroy;
        var e = ps.emission;
        e.rateOverTime = 0f;
        e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var s = ps.shape;
        s.shapeType = ParticleSystemShapeType.Sphere;
        s.radius = 0.35f;
        var shrink = ps.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mats.Glow("dot", Color.white);
        ps.Play();
    }
}

public class Drift : MonoBehaviour
{
    void Update()
    {
        var p = transform.position + Vector3.right * (Time.deltaTime * 0.25f);
        if (p.x > 42f) p.x = -42f;
        transform.position = p;
    }
}
