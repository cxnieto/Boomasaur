using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BoomSetup
{
    const string Root = "Assets/Boomasaur/", Tex = Root + "Resources/Tex/", ScenePath = Root + "Scenes/Main.unity";

    static Material Mat(string name)
    {
        string path = Tex + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(Shader.Find("Boomasaur/" + name));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    [MenuItem("Boomasaur/Build Scene")]
    public static void BuildScene()
    {
        var skin = Mat("Skin");
        skin.SetTexture("_Scales", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "scales.png"));
        skin.SetTexture("_CrackTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "cracks.png"));
        Mat("Flora");
        Mat("Sky");
        Mat("Glow");
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        AssetDatabase.SaveAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Main").AddComponent<Main>();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("Boomasaur: scene ready");
    }

    [MenuItem("Boomasaur/Build Windows")]
    public static void BuildWindows()
    {
        string path = Path.Combine("Builds", "Windows", "Boomasaur.exe");
        var s = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, BuildTarget.StandaloneWindows64, BuildOptions.None).summary;
        Debug.Log($"Boomasaur build: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize / (1024 * 1024)} MB, path={path}");
    }

    [MenuItem("Boomasaur/Clear Progress")]
    public static void ClearProgress()
    {
        foreach (string f in new[] { "boomasaur.sav", "boomasaur.sav.bak" })
        {
            string p = Path.Combine(Application.persistentDataPath, f);
            if (File.Exists(p)) File.Delete(p);
        }
        Debug.Log("Boomasaur: progress cleared");
    }
}
