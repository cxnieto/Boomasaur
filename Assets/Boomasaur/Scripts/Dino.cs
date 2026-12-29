using System.Collections.Generic;
using UnityEngine;

/// Moves a rigged dinosaur by code: every species shares bone names, so one set of gaits fits them all.
public class Dino : MonoBehaviour
{
    public enum Mood { Wander, Stay, Panic, Down }

    static readonly int Flash = Shader.PropertyToID("_Flash"), Char = Shader.PropertyToID("_Char");
    static readonly List<Dino> crowd = new();
    static readonly HashSet<string> quads = new() { "proto", "dimetro", "stego", "anky", "trike", "brachio", "mammoth", "saber", "turtle", "glypto", "shrew", "frog", "beaver", "elk", "newt" };

    public string key;
    public Mood mood;
    public float height = 2f, radius = 1f, lift;
    public Vector3 home, anchor;
    public float space = 0.6f;
    public Transform look;

    readonly Dictionary<string, Transform> bones = new();
    readonly List<(Transform t, Quaternion rest)> rests = new();
    Renderer[] skins;
    MaterialPropertyBlock block;
    Transform body;
    Vector3 target, push;
    float phase, seed, wait, speed, roar, squash, flash, charred, turn, peck, act, rest = 3f, lead, sway;
    int habit;
    bool quad, flyer;

    public bool Flies => flyer;

    void OnEnable() => crowd.Add(this);
    void OnDisable() => crowd.Remove(this);

    public static Dino Make(string model, Transform parent, Vector3 at, float scale)
    {
        var root = new GameObject(model);
        root.transform.SetParent(parent, false);
        root.transform.position = at;
        var d = root.AddComponent<Dino>();
        d.key = model.TrimEnd('0', '1', '2');
        var prefab = Resources.Load<GameObject>("Dinos/" + model);
        if (!prefab) { Debug.LogError("Missing dinosaur " + model); return d; }
        d.body = Instantiate(prefab, root.transform).transform;
        d.body.localScale *= scale;
        d.Setup(Mats.Skin(model));
        return d;
    }

    void Setup(Material mat)
    {
        skins = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
        foreach (var r in skins)
        {
            r.sharedMaterial = mat;
            if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = false;
        }
        foreach (var t in body.GetComponentsInChildren<Transform>())
        {
            bones[t.name] = t;
            rests.Add((t, t.localRotation));
        }
        quad = quads.Contains(key);
        flyer = key == "ptera";
        seed = Random.value * 100f;
        home = anchor = target = transform.position;
        rest = Random.Range(1f, 9f);
        height = 0f;
        float wide = 0f;
        foreach (var r in skins)
        {
            height = Mathf.Max(height, r.bounds.max.y - transform.position.y);
            wide = Mathf.Max(wide, r.bounds.extents.x + r.bounds.extents.z);
        }
        space = Mathf.Clamp(wide * 0.36f, 0.35f, 1.7f);
        radius = Mathf.Clamp(height * 0.55f, 0.5f, 1.3f);
        // the head tells us which way the model really faces
        if (bones.TryGetValue("head", out var head) && bones.TryGetValue("hips", out var hips))
        {
            var f = transform.InverseTransformPoint(head.position) - transform.InverseTransformPoint(hips.position);
            f.y = 0f;
            if (f.sqrMagnitude > 1e-4f) body.localRotation = Quaternion.FromToRotation(f.normalized, Vector3.forward) * body.localRotation;
        }
        var box = gameObject.AddComponent<BoxCollider>();
        box.center = Vector3.up * height * 0.5f;
        box.size = new Vector3(radius * 1.3f, height, radius * 2f);
    }

    public void Face(Vector3 p)
    {
        p -= transform.position;
        p.y = 0f;
        if (p.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(p);
    }

    /// Stands somewhere else from now on. Quiet ones are simply there; the others walk.
    public void Settle(Vector3 at, bool quiet)
    {
        home = target = at;
        if (quiet) transform.position = at;
    }

    public void Hop() { squash = 1f; flash = 0.5f; }
    public void Shine() => flash = 1f;

    public void Roar(float volume = 0.5f)
    {
        if (roar > 0f) return;
        roar = 1f;
        string v = key == "para" ? "v_honk" : flyer ? "v_shriek" : key is "rex" or "carno" or "spino" ? "v_king" : height > 2.4f ? "v_big" : height > 1.4f ? "v_mid" : "v_small";
        Sound.Play(v, volume, Mathf.Lerp(1.35f, 0.9f, height / 4f), 0.08f);
    }

    public void Burn() { charred = 1f; mood = Mood.Down; }

    void Turn(string bone, Vector3 axis, float angle)
    {
        if (angle != 0f && bones.TryGetValue(bone, out var t)) t.Rotate(transform.TransformDirection(axis), angle, Space.World);
    }

    void Update()
    {
        if (!body) return;
        float dt = Time.deltaTime, time = Time.time + seed;
        Steer(dt);

        foreach (var (t, rest) in rests) t.localRotation = rest;
        float stride = Mathf.Clamp01(speed / 0.6f), rate = (mood == Mood.Panic ? 15f : 7.5f) / Mathf.Sqrt(Mathf.Max(0.5f, height));
        phase += dt * rate * stride;
        roar = Mathf.MoveTowards(roar, 0f, dt / Mathf.Lerp(0.7f, 1.7f, height / 4f));
        float open = Mathf.Sin(Mathf.Clamp01(roar) * Mathf.PI), swing = 27f * stride;

        for (int g = 0; g < 2; g++)
        {
            string side = g == 0 ? "L" : "R";
            float s = Mathf.Sin(phase + g * Mathf.PI), up = Mathf.Max(0f, Mathf.Cos(phase + g * Mathf.PI));
            Turn("leg" + side + "1", Vector3.right, -s * swing);
            Turn("leg" + side + "2", Vector3.right, up * swing * (quad ? 1.1f : 0.9f));
            if (!quad) { Turn("leg" + side + "3", Vector3.right, -up * swing * 0.7f + s * swing * 0.3f); Turn("leg" + side + "4", Vector3.right, up * swing * 0.8f); }
            float sign = g == 0 ? 1f : -1f;
            if (flyer)
            {
                float flap = Mathf.Sin(time * 5.5f) * 26f;
                Turn("arm" + side + "1", Vector3.forward, Side(side) * (flap + 6f));
                Turn("arm" + side + "2", Vector3.forward, Side(side) * (Mathf.Sin(time * 5.5f - 0.7f) * 20f));
                Turn("arm" + side + "3", Vector3.forward, Side(side) * (Mathf.Sin(time * 5.5f - 1.3f) * 24f));
            }
            else if (quad)
            {
                Turn("arm" + side + "1", Vector3.right, s * swing);
                Turn("arm" + side + "2", Vector3.right, Mathf.Max(0f, -Mathf.Cos(phase + g * Mathf.PI)) * swing);
            }
            else
            {
                Turn("arm" + side + "1", Vector3.right, Mathf.Sin(time * 1.7f + g) * 7f - open * 28f + (mood == Mood.Panic ? Mathf.Sin(time * 19f + g * 2f) * 40f - 40f : 0f));
                Turn("arm" + side + "2", Vector3.right, Mathf.Sin(time * 2.1f + g) * 6f);
            }
        }

        Habit(dt, time);
        // the body leans into a run and the tail swings out of every turn
        lead = Mathf.Lerp(lead, stride * (mood == Mood.Panic ? 13f : 4f), 1f - Mathf.Exp(-dt * 7f));
        sway = Mathf.Lerp(sway, -turn * stride, 1f - Mathf.Exp(-dt * 4f));
        Turn("spine", Vector3.right, lead);
        Turn("neck", Vector3.right, -lead * 0.7f);
        for (int i = 1; i <= 3; i++) Turn("tail" + i, Vector3.up, sway * 0.22f * i);

        float breath = Mathf.Sin(time * 1.9f), graze = Mathf.SmoothStep(0f, 1f, peck) * (key == "brachio" ? -10f : 24f);
        Turn("spine", Vector3.right, breath * 1.2f - open * 5f);
        Turn("chest", Vector3.right, -breath * 1.2f - open * 6f + graze * 0.3f);
        Turn("neck", Vector3.right, breath * 2f - open * 12f + graze + Mathf.Sin(phase * 2f) * 3f * stride);
        Turn("neck2", Vector3.right, graze * 0.6f - open * 6f);
        Turn("head", Vector3.right, -breath * 2f - open * 10f - graze * 0.4f);
        Turn("neck", Vector3.up, turn * 0.5f);
        Turn("head", Vector3.up, turn * 0.6f + Mathf.Sin(time * 0.6f) * 9f);
        Turn("jaw", Vector3.right, open * 26f + (peck > 0.6f ? Mathf.Abs(Mathf.Sin(time * 9f)) * 12f : 0f));
        for (int i = 1; i <= 3; i++) Turn("tail" + i, Vector3.up, Mathf.Sin(time * 1.6f - i * 0.8f) * (6f + 4f * i) * (1f + stride * 0.6f));

        squash = Mathf.MoveTowards(squash, 0f, dt * 2.6f);
        float q = Mathf.Sin(squash * Mathf.PI * 2f) * squash * 0.16f, hop = Mathf.Sin(Mathf.Clamp01(squash) * Mathf.PI) * 0.18f * Mathf.Min(1f, height);
        transform.localScale = new Vector3(1f - q * 0.5f, 1f + q, 1f - q * 0.5f);
        float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.05f * stride + (flyer ? Mathf.Sin(time * 1.1f) * 0.22f : 0f);
        body.localPosition = Vector3.up * (hop + bob + lift);

        if (flash > 0f || charred > 0f)
        {
            flash = Mathf.MoveTowards(flash, 0f, dt * 3f);
            block.SetFloat(Flash, flash);
            block.SetFloat(Char, charred);
            foreach (var r in skins) r.SetPropertyBlock(flash > 0f || charred > 0f ? block : null);
        }
    }

    // what each one does when nothing is going on: shake it off, stretch and yawn, paw the ground, or look around
    void Habit(float dt, float time)
    {
        if (act <= 0f)
        {
            if (speed > 0.05f || mood is Mood.Panic or Mood.Down || peck > 0f || (rest -= dt) > 0f) return;
            rest = Random.Range(5f, 14f);
            habit = Random.Range(0, 4);
            act = 1f;
        }
        act = Mathf.Max(0f, act - dt / (habit == 0 ? 0.9f : 1.9f));
        float e = Mathf.Sin(act * Mathf.PI);
        switch (habit)
        {
            case 0:
                float shake = Mathf.Sin(time * 30f) * e;
                Turn("spine", Vector3.forward, shake * 7f);
                Turn("neck", Vector3.forward, -shake * 12f);
                Turn("head", Vector3.forward, shake * 16f);
                Turn("tail1", Vector3.up, shake * 18f);
                break;
            case 1:
                Turn("chest", Vector3.right, e * 14f);
                Turn("neck", Vector3.right, -e * 26f);
                Turn("jaw", Vector3.right, e * 24f);
                Turn("tail1", Vector3.right, e * 16f);
                break;
            case 2:
                Turn((quad ? "arm" : "leg") + "L1", Vector3.right, -e * Mathf.Abs(Mathf.Sin(time * 6f)) * 24f);
                Turn("neck", Vector3.right, e * 14f);
                break;
            default:
                float look = Mathf.Sin(time * 2.2f) * e;
                Turn("neck", Vector3.up, look * 22f);
                Turn("head", Vector3.up, look * 24f);
                Turn("head", Vector3.right, -e * 9f);
                break;
        }
    }

    // how far the neighbours push this one, looked up every few frames
    void Elbow()
    {
        if ((Time.frameCount + GetInstanceID() & 3) != 0) return;
        push = Vector3.zero;
        foreach (var o in crowd)
        {
            if (o == this || o.mood == Mood.Down || Mathf.Abs(o.lift - lift) > 1.2f) continue;
            var d = transform.position - o.transform.position;
            d.y = 0f;
            float reach = space + o.space, far = d.magnitude;
            if (far < reach) push += (far > 0.01f ? d / far : transform.right) * (reach - far);
        }
        push = Vector3.ClampMagnitude(push, 1f);
    }

    // left arms sit on +x in the rig; which side that is on screen depends on the import, so ask the bone
    float Side(string side) => bones.TryGetValue("arm" + side + "1", out var t) && transform.InverseTransformPoint(t.position).x > 0f ? 1f : -1f;

    void Steer(float dt)
    {
        var p = transform.position;
        if (mood is Mood.Down) { speed = 0f; return; }
        if (mood == Mood.Stay)
        {
            speed = 0f;
            Graze(dt);
            if (look) Aim(look.position, dt);
            return;
        }
        var to = target - p;
        to.y = 0f;
        float want = mood == Mood.Panic ? 3.6f : 0.55f * Mathf.Sqrt(Mathf.Max(0.6f, height));
        Elbow();
        if (push.sqrMagnitude > 0.004f)
        {
            // somebody is in the way: step aside, and walk somewhere else if they are standing on the path
            p += push * (dt * 1.5f);
            p.y = Valley.Ground(p.x, p.z);
            transform.position = p;
            if (mood == Mood.Wander && Vector3.Dot(push, to) < 0f && push.sqrMagnitude > 0.03f) { target = p + push.normalized * 0.4f; to = target - p; to.y = 0f; }
        }
        if (to.magnitude < 0.15f)
        {
            speed = Mathf.MoveTowards(speed, Mathf.Min(0.5f, push.magnitude), dt * 3f);
            Graze(dt);
            if ((wait -= dt) > 0f && mood != Mood.Panic) return;
            wait = Random.Range(2.5f, 9f);
            float r = mood == Mood.Panic ? 4f : 0.75f;
            var o = Random.insideUnitCircle * r;
            target = home + new Vector3(o.x, 0f, o.y);
            if (mood == Mood.Wander && Random.value < 0.06f) Roar(0.12f);
            return;
        }
        peck = Mathf.MoveTowards(peck, 0f, dt * 2f);
        speed = Mathf.MoveTowards(speed, want, dt * 4f);
        var dir = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), dt * (mood == Mood.Panic ? 420f : 130f));
        turn = Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, Quaternion.LookRotation(to).eulerAngles.y), -40f, 40f);
        transform.rotation = dir;
        p += transform.forward * (speed * dt * Mathf.Clamp01(Vector3.Dot(transform.forward, to.normalized)));
        p.y = Valley.Ground(p.x, p.z);
        transform.position = p;
    }

    void Graze(float dt)
    {
        peck = Mathf.MoveTowards(peck, Mathf.PerlinNoise(Time.time * 0.13f, seed) > 0.6f ? 1f : 0f, dt * 1.4f);
        turn = Mathf.MoveTowards(turn, 0f, dt * 40f);
    }

    void Aim(Vector3 at, float dt)
    {
        at -= transform.position;
        at.y = 0f;
        if (at.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(at), dt * 120f);
    }
}
