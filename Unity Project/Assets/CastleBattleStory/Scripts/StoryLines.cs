using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every story line comes from Assets/CastleBattleStory/Resources/Story/Dialogue.txt, so you can change
/// what anyone says with Notepad. Each line there is:   key | who says it | the words
/// Use \n in the words for a new line. Lines starting with # are notes. If a key is missing, the original line is used.
/// </summary>
public static class StoryLines
{
    static Dictionary<string, string> lines;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { lines = null; }

    public static string L(string key, string fallback)
    {
        Load();
        string v;
        return lines.TryGetValue(key, out v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;
    }

    static void Load()
    {
        if (lines != null) return;
        lines = new Dictionary<string, string>();
        var file = Resources.Load<TextAsset>("Story/Dialogue");
        if (file == null) return;
        foreach (var raw in file.text.Split('\n'))
        {
            var row = raw.Trim();
            if (row.Length == 0 || row.StartsWith("#")) continue;
            var parts = row.Split(new[] { '|' }, 3);
            if (parts.Length < 3) continue;
            lines[parts[0].Trim()] = parts[2].Trim().Replace("\\n", "\n");
        }
    }
}
