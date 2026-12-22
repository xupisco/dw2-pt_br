using System.Collections.Concurrent;
using System.Reflection;
using DistantWorlds.Types;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// GameText.txt in Portuguese. The game reads every interface string through TextResolver.GetText(tag) from one
/// dictionary (_Text) filled by LoadText. We parse our file with the game's own parser, write it over _Text and
/// also answer GetText, so it works whether we start before or after the game loads its text.
/// </summary>
internal static class Text
{
    private static readonly FieldInfo textField = AccessTools.Field(typeof(TextResolver), "_Text");
    private static Dictionary<string, string> translation = new();

    /// <summary>Our Portuguese for a game text key, or null.</summary>
    internal static string Pt(string key) => key != null && translation.TryGetValue(key, out string pt) ? pt : null;

    /// <summary>The game text keys whose Portuguese is this text (the way back to the English name).</summary>
    internal static IEnumerable<string> KeysOf(string pt) => pt == null ? Enumerable.Empty<string>()
        : translation.Where(kv => kv.Value == pt).Select(kv => kv.Key);

    /// <summary>Our Portuguese for every key that starts with this.</summary>
    internal static IEnumerable<string> PtOf(string keyStart) => translation.Where(kv => kv.Key.StartsWith(keyStart, StringComparison.Ordinal)).Select(kv => kv.Value);
    private static HashSet<string> ownTexts = new();
    private static readonly ConcurrentDictionary<string, byte> missing = new();

    /// <summary>Reads the files in order; a later file's entries win (the upstream text, then our overrides).</summary>
    public static void Load(params string[] paths)
    {
        var merged = new Dictionary<string, string>();
        foreach (string path in paths)
        {
            if (!File.Exists(path))
            {
                Log.Warn("Translation file not found: " + path);
                continue;
            }
            if (new FileInfo(path).Length == 0)
            {
                continue;
            }
            var parsed = Parse(path);
            int replaced = parsed.Keys.Count(merged.ContainsKey);
            foreach (var pair in parsed)
            {
                merged[pair.Key] = pair.Value;
            }
            Log.Info($"Text {Path.GetFileName(path)}: {parsed.Count} entries ({replaced} replace earlier ones)");
        }
        translation = merged;
        ownTexts = new HashSet<string>(merged.Values);
        DescribeGameText("at start");
        ApplyToGame("at start");
    }

    /// <summary>With the game's own parser (same escapes and line breaks as GameText.txt), else ours.</summary>
    internal static Dictionary<string, string> Parse(string path)
    {
        var parsed = new Dictionary<string, string>();
        try
        {
            var parse = AccessTools.Method(typeof(TextResolver), "ParseStream");
            using var stream = File.OpenRead(path);
            parse.Invoke(null, new object[] { path, stream, parsed });
            return parsed;
        }
        catch (Exception e)
        {
            Log.Warn($"The game's parser failed on {Path.GetFileName(path)}, using ours: {(e.InnerException ?? e).Message}");
            return ParseOwn(path);
        }
    }

    public static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(TextResolver), nameof(TextResolver.LoadText)),
            prefix: new HarmonyMethod(typeof(Text), nameof(LoadTextPrefix)),
            postfix: new HarmonyMethod(typeof(Text), nameof(LoadTextPostfix)));
        harmony.Patch(AccessTools.Method(typeof(TextResolver), nameof(TextResolver.Freeze)),
            postfix: new HarmonyMethod(typeof(Text), nameof(FreezePostfix)));
        // Before other mods' postfixes (Harmony runs a higher priority first): a mod that replaces one text in some
        // context (Settings Keeper's "Docked at X" for a ship in a yard) then gets the last word, instead of the
        // translation writing over its text.
        harmony.Patch(AccessTools.Method(typeof(TextResolver), nameof(TextResolver.GetText)),
            postfix: new HarmonyMethod(typeof(Text), nameof(GetTextPostfix)) { priority = Priority.High });
    }

    private static void LoadTextPrefix(string filename) => Log.Info("Game LoadText: " + filename);

    private static void LoadTextPostfix() => ApplyToGame("after LoadText");

    private static void FreezePostfix()
    {
        DescribeGameText("after Freeze");
        ApplyToGame("after Freeze");
    }

    private static void GetTextPostfix(string tag, ref string __result)
    {
        if (tag == null)
        {
            return;
        }
        if (Core.Watch.Count > 0 && Core.Watch.Contains(tag))
        {
            LogCaller(tag);
        }
        if (translation.TryGetValue(tag, out string pt))
        {
            __result = Core.Mark ? "^" + pt : pt;
            return;
        }
        // Some game code looks up a text it already looked up: the Galactopedia's category headings are
        // GetText(GetText("Game Concepts")). In English that lands on a key whose text is the key itself; in
        // Portuguese "Conceitos do Jogo" is no key at all, so the game would show "KEY NOT FOUND".
        if (ownTexts.Contains(tag) && (__result == null || __result.StartsWith("KEY NOT FOUND", StringComparison.Ordinal)))
        {
            __result = tag;
            return;
        }
        if (missing.TryAdd(tag, 0))
        {
            Log.Info($"MISSING [{tag}] = [{__result}]");
        }
        if (Core.Mark && __result != null)
        {
            __result = "~" + __result;
        }
    }

    private static readonly HashSet<string> callers = new();

    /// <summary>Logs, once per distinct caller, which game methods asked for a watched key.</summary>
    private static void LogCaller(string tag)
    {
        var frames = new System.Diagnostics.StackTrace(2, false).GetFrames()
            .Select(f => f.GetMethod())
            .Where(m => m?.DeclaringType != null
                && !m.DeclaringType.FullName.StartsWith("DW2PtBr", StringComparison.Ordinal)
                && !m.DeclaringType.FullName.StartsWith("HarmonyLib", StringComparison.Ordinal)
                && m.Name != nameof(TextResolver.GetText))
            .Take(4)
            .Select(m => $"{m.DeclaringType.Name}.{m.Name}");
        string chain = string.Join(" < ", frames);
        lock (callers)
        {
            if (callers.Count < 200 && callers.Add(tag + "|" + chain))
            {
                Log.Info($"WATCH [{tag}] asked by {chain}");
            }
        }
    }

    private static void DescribeGameText(string when)
    {
        object value = textField?.GetValue(null);
        string count = value is System.Collections.ICollection c ? c.Count.ToString() : "?";
        Log.Info($"Game text {when}: {value?.GetType().FullName ?? "null"}, {count} entries");
    }

    /// <summary>Writes our entries over the game's dictionary, when it is a writable one.</summary>
    private static void ApplyToGame(string when)
    {
        if (textField?.GetValue(null) is not IDictionary<string, string> game || game.IsReadOnly || game.Count == 0)
        {
            return;
        }
        int replaced = 0;
        int added = 0;
        try
        {
            foreach (var pair in translation)
            {
                if (game.ContainsKey(pair.Key))
                {
                    replaced++;
                }
                else
                {
                    added++;
                }
                game[pair.Key] = pair.Value;
            }
            Log.Info($"Applied {when}: {replaced} replaced, {added} not in the game's text");
        }
        catch (Exception e)
        {
            Log.Warn($"Could not write into the game's text {when}: {e.Message}");
        }
    }

    /// <summary>Fallback: "key<tabs>;text" per line, as GameText.txt is written.</summary>
    private static Dictionary<string, string> ParseOwn(string path)
    {
        var result = new Dictionary<string, string>();
        foreach (string line in File.ReadAllLines(path))
        {
            int i = line.IndexOf(';');
            if (i <= 0)
            {
                continue;
            }
            string key = line.Substring(0, i).Trim();
            if (key.Length > 0)
            {
                result[key] = line.Substring(i + 1).Replace("\\n", "\n");
            }
        }
        return result;
    }
}
