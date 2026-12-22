using System.Collections.Generic;
using UnityEngine;

public class Sound : MonoBehaviour
{
    static Sound me;
    static readonly Dictionary<string, AudioClip> clips = new();
    readonly AudioSource[] voices = new AudioSource[14];
    readonly AudioSource[] decks = new AudioSource[2];
    int next, deck;
    float duck = 1f;
    string song;

    static Sound Me
    {
        get
        {
            if (me) return me;
            me = new GameObject("Sound").AddComponent<Sound>();
            DontDestroyOnLoad(me.gameObject);
            for (int i = 0; i < me.voices.Length; i++) me.voices[i] = me.gameObject.AddComponent<AudioSource>();
            for (int i = 0; i < 2; i++)
            {
                me.decks[i] = me.gameObject.AddComponent<AudioSource>();
                me.decks[i].loop = true;
                me.decks[i].volume = 0f;
            }
            return me;
        }
    }

    static AudioClip Clip(string path)
    {
        if (!clips.TryGetValue(path, out var c) || !c) clips[path] = c = Resources.Load<AudioClip>(path);
        return c;
    }

    public static void Play(string name, float volume = 1f, float pitch = 1f, float wobble = 0.04f)
    {
        var clip = Clip("Sfx/" + name);
        if (!clip || Options.Sfx <= 0f) return;
        var v = Me.voices[me.next++ % me.voices.Length];
        v.clip = clip;
        v.pitch = pitch * Random.Range(1f - wobble, 1f + wobble);
        v.volume = volume * Options.Sfx;
        v.Play();
    }

    public static void Song(string name)
    {
        if (Me.song == name) return;
        me.song = name;
        me.deck = 1 - me.deck;
        var d = me.decks[me.deck];
        d.clip = Clip("Music/" + name);
        d.volume = 0f;
        d.Play();
    }

    public static void Duck(float to) => Me.duck = to;

    void Update()
    {
        for (int i = 0; i < 2; i++)
        {
            float target = i == deck ? Options.Music * 0.7f * duck : 0f;
            decks[i].volume = Mathf.MoveTowards(decks[i].volume, target, Time.unscaledDeltaTime * 0.6f);
            if (decks[i].volume <= 0f && i != deck && decks[i].isPlaying) decks[i].Stop();
        }
    }
}
