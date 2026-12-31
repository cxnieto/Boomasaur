using System;
using System.Globalization;
using System.IO;
using Boom.Core;
using UnityEngine;

public static class Save
{
    static string File_ => Path.Combine(Application.persistentDataPath, "boomasaur.sav");
    static string Spare => File_ + ".bak";

    public static Profile Profile;
    public static Run Run;
    public static bool Exists => File.Exists(File_) || File.Exists(Spare);
    public static int Today => (int)(DateTime.Now.Date - new DateTime(1970, 1, 1)).TotalDays;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        Profile = null;
        Run = null;
        Application.runInBackground = true;
        Options.Apply();
    }

    public static bool Load()
    {
        foreach (string path in new[] { File_, Spare })
        {
            try
            {
                if (File.Exists(path) && Codec.Read(File.ReadAllText(path), out Profile, out Run)) return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogWarning(e.Message); }
        }
        Fresh();
        return false;
    }

    public static void Fresh()
    {
        Profile = new Profile { seed = (uint)DateTime.UtcNow.Ticks | 1 };
        Run = new Run();
    }

    public static bool Write()
    {
        if (Profile == null) return false;
        Profile.saved = DateTime.UtcNow.Ticks;
        try
        {
            string next = File_ + ".new";
            File.WriteAllText(next, Codec.Write(Profile, Run));
            if (File.Exists(File_)) File.Copy(File_, Spare, true);
            File.Copy(next, File_, true);
            File.Delete(next);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning(e.Message);
            return false;
        }
    }

    public static string Export() => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(Codec.Write(Profile, Run)));

    public static bool Import(string code)
    {
        try
        {
            string text = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String((code ?? "").Trim()));
            if (!Codec.Read(text, out var p, out var r)) return false;
            Profile = p;
            Run = r;
            return Write();
        }
        catch (FormatException) { return false; }
    }

    public static void Erase()
    {
        if (File.Exists(File_)) File.Delete(File_);
        if (File.Exists(Spare)) File.Delete(Spare);
        Fresh();
    }

    public static double SecondsAway => Profile.saved <= 0 ? 0 : Math.Max(0, (DateTime.UtcNow - new DateTime(Profile.saved, DateTimeKind.Utc)).TotalSeconds);
}

public static class Options
{
    const string K = "Boomasaur.";
    static bool B(string k, bool d) => PlayerPrefs.GetInt(K + k, d ? 1 : 0) == 1;
    static void Put(string k, bool v) => PlayerPrefs.SetInt(K + k, v ? 1 : 0);

    public static float Music { get => PlayerPrefs.GetFloat(K + "Music", 0.6f); set => PlayerPrefs.SetFloat(K + "Music", value); }
    public static float Sfx { get => PlayerPrefs.GetFloat(K + "Sfx", 0.8f); set => PlayerPrefs.SetFloat(K + "Sfx", value); }
    public static int Style { get => PlayerPrefs.GetInt(K + "Numbers", 0); set => PlayerPrefs.SetInt(K + "Numbers", value); }
    public static bool Calm { get => B("Calm", false); set => Put("Calm", value); }
    public static bool Contrast { get => B("Contrast", false); set => Put("Contrast", value); }
    public static bool Hold { get => B("Hold", true); set => Put("Hold", value); }
    public static bool Rumble { get => B("Rumble", true); set => Put("Rumble", value); }
    static bool? full;
    public static bool Full
    {
        get => full ??= Screen.fullScreen;
        set
        {
            full = value;
            var r = Screen.currentResolution;
            if (value) Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(r.width * 3 / 4, r.height * 3 / 4, FullScreenMode.Windowed);
        }
    }
    public static bool AutoAim { get => B("AutoAim", false); set => Put("AutoAim", value); }

    public static bool Light { get => B("Light", false); set { Put("Light", value); Apply(); } }
    public static bool Spanish { get => PlayerPrefs.GetInt(K + "Spanish", Application.systemLanguage == SystemLanguage.Spanish ? 1 : 0) == 1; set => Put("Spanish", value); }

    public static void Apply()
    {
        QualitySettings.vSyncCount = Light ? 0 : 1;
        Application.targetFrameRate = Light ? 60 : -1;
        QualitySettings.shadowDistance = Light ? 34f : 60f;
    }

    public static string N(double v) => Loc.Words(Numbers.Format(v, (NumberStyle)Style));
}
