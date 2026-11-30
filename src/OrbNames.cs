using System.Text.Json;
using DistantWorlds.Types;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// "Gas Giant Planet" is built by the game as type + " " + category; in Portuguese the noun comes first and the
/// adjective agrees with it: "Planeta Gigante Gasoso", "Lua Gelada". Full texts per category and OrbTypeId come
/// from text\OrbTypeDescription.json; a type missing there gets the noun moved to the front.
/// </summary>
internal static class OrbNames
{
    private static readonly Dictionary<(string Category, int TypeId), string> table = new();
    private static readonly HashSet<string> logged = new();

    public static void Load(string path)
    {
        if (!File.Exists(path))
        {
            Log.Warn("Orb type texts not found: " + path);
            return;
        }
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var category in doc.RootElement.EnumerateObject())
        {
            if (category.Value.ValueKind != JsonValueKind.Object)
            {
                continue;
            }
            foreach (var entry in category.Value.EnumerateObject())
            {
                if (int.TryParse(entry.Name, out int id))
                {
                    table[(category.Name, id)] = entry.Value.GetString();
                }
            }
        }
        Log.Info($"Orb type texts: {table.Count}");
    }

    /// <summary>The full Portuguese text for a type in a category (Star, Planet, Moon, Asteroid), or null.</summary>
    public static string Lookup(string category, int typeId) =>
        table.TryGetValue((category, typeId), out string text) ? text : null;

    public static void Install(Harmony harmony) =>
        harmony.Patch(AccessTools.Method(typeof(TextHelper), nameof(TextHelper.ResolveOrbTypeDescription), new[] { typeof(Orb) }),
            postfix: new HarmonyMethod(typeof(OrbNames), nameof(Postfix)));

    private static void Postfix(Orb orb, ref string __result)
    {
        if (orb == null || string.IsNullOrEmpty(__result))
        {
            return;
        }
        string category = orb.Category.ToString();
        if (category != "Planet" && category != "Moon")
        {
            return;
        }
        string noun = TextResolver.GetText(category);
        string original = __result;
        int typeId = -1;
        try
        {
            typeId = orb.GetOrbType()?.OrbTypeId ?? -1;
        }
        catch
        {
        }
        // Only the game's "<type> <noun>" form is rewritten; anything else is left as it is.
        if (string.IsNullOrEmpty(noun) || !__result.EndsWith(" " + noun, StringComparison.Ordinal))
        {
            Note($"left as is: [{original}] ({category}, type {typeId})");
            return;
        }
        __result = table.TryGetValue((category, typeId), out string text)
            ? text
            : noun + " " + __result.Substring(0, __result.Length - noun.Length - 1);
        Note($"[{original}] -> [{__result}] ({category}, type {typeId})");
    }

    private static void Note(string text)
    {
        lock (logged)
        {
            if (logged.Count < 60 && logged.Add(text))
            {
                Log.Info("Orb type: " + text);
            }
        }
    }
}
