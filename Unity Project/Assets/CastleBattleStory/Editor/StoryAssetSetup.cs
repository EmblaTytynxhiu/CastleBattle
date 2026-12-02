using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time setup for Story mode, done automatically when Unity opens the project:
///  - moves Assets/CastleBattleStory/Art and /Audio into Resources/Story/ (so the game can load them),
///  - makes the Characters and Music folders for your own pictures and songs,
///  - imports every picture under CastleBattleStory as a Sprite.
/// Menu: Tools > Castle Battle > Story > ...
/// </summary>
[InitializeOnLoad]
public static class StoryAssetSetup
{
    const string Root = "Assets/CastleBattleStory";
    const string Res = Root + "/Resources";
    const string Story = Res + "/Story";

    static StoryAssetSetup() { EditorApplication.delayCall += Setup; }

    [MenuItem("Tools/Castle Battle/Story/Fix Story Assets")]
    public static void Setup()
    {
        if (!AssetDatabase.IsValidFolder(Root)) return;
        Folder(Root, "Resources");
        Folder(Res, "Story");
        Move(Root + "/Art", Story + "/Art");
        Move(Root + "/Audio", Story + "/Audio");
        Folder(Story, "Characters");
        Folder(Story, "Music");
        Readme(Story + "/Characters/README.txt",
            "Put your character pictures here (PNG, transparent background), named exactly:\n" +
            "naruto, sasuke, akainu, luffy, valentine, johnny, gyro, gogeta, broly, ichigo, cooler, frieza, aizen, griffith, guts\n" +
            "e.g. naruto.png  -  a missing one shows a grey box with the name.");
        Readme(Story + "/Music/README.txt",
            "Put your songs here (mp3, ogg or wav), named exactly:\n" +
            "intro_song (starts 0:00), naruto_song (0:00), hype_song (1:18), walkin_song (3:35), gogeta_song (0:07),\n" +
            "ichigo_song (0:00), aizen_song (0:46), final_song (4:00), griffith_song (0:46)\n" +
            "The start times are set in the story scripts. A missing song is simply skipped.");
        FixSprites();
        MakeKingSet();
    }

    // the game's own King frames, for the story cutscenes
    const string KingDir = "Assets/CastleBattle/UI/Sprites/King";

    static void MakeKingSet()
    {
        if (!AssetDatabase.IsValidFolder(KingDir)) { Debug.LogWarning("[Story] King frames not found in " + KingDir); return; }
        string path = Story + "/StoryKings.asset";
        var set = AssetDatabase.LoadAssetAtPath<StoryKings>(path);
        bool isNew = set == null;
        if (!isNew && set.blueIdle != null && set.blueIdle.Length > 0 && set.redFall != null && set.redFall.Length > 0) return;
        if (isNew) set = ScriptableObject.CreateInstance<StoryKings>();
        set.blueIdle = Frames("Blue/Idle"); set.blueWalk = Frames("Blue/Walk"); set.blueCheer = Frames("Blue/Cheer"); set.blueFall = Frames("Blue/Fall");
        set.redIdle = Frames("Red/Idle"); set.redWalk = Frames("Red/Walk"); set.redCheer = Frames("Red/Cheer"); set.redFall = Frames("Red/Fall");
        if (isNew) AssetDatabase.CreateAsset(set, path);
        else EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
    }

    static Sprite[] Frames(string sub)
    {
        string dir = KingDir + "/" + sub;
        if (!AssetDatabase.IsValidFolder(dir)) return new Sprite[0];
        var paths = new System.Collections.Generic.List<string>();
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { dir })) paths.Add(AssetDatabase.GUIDToAssetPath(g));
        paths.Sort(System.StringComparer.Ordinal);
        var list = new System.Collections.Generic.List<Sprite>();
        foreach (var p in paths)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (sp != null) list.Add(sp);
        }
        return list.ToArray();
    }

    static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static void Move(string from, string to)
    {
        if (!AssetDatabase.IsValidFolder(from) || AssetDatabase.IsValidFolder(to)) return;
        string err = AssetDatabase.MoveAsset(from, to);
        if (!string.IsNullOrEmpty(err)) Debug.LogWarning("[Story] Could not move " + from + ": " + err);
    }

    static void Readme(string path, string text)
    {
        if (File.Exists(path)) return;
        File.WriteAllText(path, text);
        AssetDatabase.ImportAsset(path);
    }

    static void FixSprites()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null || (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single)) continue;
            StorySpriteImport.Apply(ti);
            ti.SaveAndReimport();
        }
    }

    [MenuItem("Tools/Castle Battle/Story/Reset Story Progress")]
    static void ResetProgress()
    {
        StoryMode.ResetStory();
        foreach (var t in StoryMode.Trophies) PlayerPrefs.DeleteKey("CBS_Ach_" + t.id);
        foreach (var k in StorySpecial.PlayerKinds) PlayerPrefs.DeleteKey("CBS_Fired_" + k);
        PlayerPrefs.Save();
        Debug.Log("[Story] Story progress and trophies reset.");
    }

    [MenuItem("Tools/Castle Battle/Story/Unlock All Chapters")]
    static void UnlockAll()
    {
        for (int i = 0; i < StoryMode.Count; i++) PlayerPrefs.SetInt("CBS_Done_" + i, 1);
        PlayerPrefs.Save();
        Debug.Log("[Story] All chapters unlocked.");
    }
}

/// <summary>New pictures under CastleBattleStory (e.g. your character PNGs) come in as Sprites.</summary>
public class StorySpriteImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/CastleBattleStory/")) return;
        Apply((TextureImporter)assetImporter);
    }

    // the story songs are long: stream them instead of loading the whole song into memory
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("/CastleBattleStory/Resources/Story/Music/")) return;
        var ai = (AudioImporter)assetImporter;
        var st = ai.defaultSampleSettings;
        st.loadType = AudioClipLoadType.Streaming;
        ai.defaultSampleSettings = st;
        ai.loadInBackground = true;
    }

    public static void Apply(TextureImporter ti)
    {
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = 2048;
    }
}
