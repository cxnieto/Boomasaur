using System.Collections.Generic;
using UnityEngine;

public static class Mats
{
    static readonly Dictionary<string, Material> all = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clean() => all.Clear();

    static Material Get(string key, string source, System.Action<Material> set)
    {
        if (all.TryGetValue(key, out var m) && m) return m;
        m = new Material(Resources.Load<Material>("Tex/" + source)) { name = key };
        set(m);
        return all[key] = m;
    }

    public static Material Skin(string model) => Get("skin " + model, "Skin", m =>
    {
        m.mainTexture = Resources.Load<Texture2D>("Dinos/" + model);
        m.SetFloat("_Tile", 5f);
        m.enableInstancing = true;
    });

    public static Material Egg(bool gold) => Get(gold ? "gold" : "egg", "Skin", m =>
    {
        m.mainTexture = Resources.Load<Texture2D>("Env/egg");
        m.SetFloat("_Tile", 3f);
        m.SetFloat("_Bump", 0.35f);
        if (gold) { m.SetColor("_Tint", new Color(1.5f, 1.05f, 0.25f)); m.SetFloat("_Gloss", 1f); }
    });

    public static Material Flora(string name) => Get("flora " + name, "Flora", m =>
    {
        m.enableInstancing = true;
        m.SetFloat("_Gloss", name is "ice" or "shards" or "crystal" or "amber" ? 0.9f : 0.12f);
        m.SetFloat("_Glow", name is "volcano" or "lavarock" or "meteor" or "land_volcano" or "far_volcano" ? 2.6f : name is "crystal" or "shroom" ? 0.8f : 0f);
    });

    public static Material Glow(string shape, Color color) => Get("glow " + shape + color, "Glow", m =>
    {
        m.mainTexture = Resources.Load<Sprite>("UI/" + shape).texture;
        m.SetColor("_Color", color);
    });
}
