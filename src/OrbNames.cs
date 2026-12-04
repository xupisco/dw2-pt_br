using System.Text.Json;
using System.Text.RegularExpressions;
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

    public static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(TextHelper), nameof(TextHelper.ResolveOrbTypeDescription), new[] { typeof(Orb) }),
            postfix: new HarmonyMethod(typeof(OrbNames), nameof(Postfix)));
        // Some panels build "<type> <Planet>" inline while drawing (the colony panel, in DrawPostScene): fixed as
        // the text is drawn, by DrawingHelper's string methods.
        int patched = 0;
        foreach (var m in AccessTools.GetDeclaredMethods(typeof(DrawingHelper)))
        {
            if (m.IsStatic && m.GetParameters().Any(p => p.Name == "text" && p.ParameterType == typeof(string)))
            {
                harmony.Patch(m, prefix: new HarmonyMethod(typeof(OrbNames), nameof(DrawTextPrefix)));
                patched++;
            }
        }
        Log.Info($"Orb type texts: {patched} drawing methods watched");
        // Messages build the type inline too, with the noun in lower case: "(Frozen Ice planet)" in the ruins
        // message came out "(Gelo Congelado planeta)" (Leandro, 2026-12-04). Fixed once, as the message is made.
        int ctors = 0;
        foreach (var c in AccessTools.GetDeclaredConstructors(typeof(EmpireMessage)).Where(c => !c.IsStatic && c.GetParameters().Length > 0))
        {
            harmony.Patch(c, postfix: new HarmonyMethod(typeof(OrbNames), nameof(MessagePostfix)));
            ctors++;
        }
        Log.Info($"Orb type texts: {ctors} message constructors watched");
    }

    private static Regex inText;
    private static int inTextCount = -1;

    private static void MessagePostfix(EmpireMessage __instance)
    {
        if (__instance == null)
        {
            return;
        }
        try
        {
            __instance.Title = FixInText(__instance.Title);
            __instance.Text = FixInText(__instance.Text);
        }
        catch
        {
        }
    }

    /// <summary>
    /// "&lt;type&gt; planeta" / "&lt;type&gt; lua" anywhere in a longer text, for the types the game knows, becomes the
    /// full Portuguese text: "Congelado planeta" -> "Planeta Congelado".
    /// </summary>
    public static string FixInText(string text)
    {
        if (string.IsNullOrEmpty(text) || !EnsureTypes())
        {
            return text;
        }
        if (inText == null || inTextCount != typeCount)
        {
            string names = string.Join("|", typeByName.Keys.OrderByDescending(n => n.Length).Select(Regex.Escape));
            string nouns = string.Join("|", new[] { planetNoun, moonNoun }.SelectMany(n => new[] { n, n.ToLowerInvariant() }).Distinct().Select(Regex.Escape));
            inText = new Regex($@"\b(?<type>{names}) (?<noun>{nouns})\b", RegexOptions.CultureInvariant);
            inTextCount = typeCount;
        }
        return inText.Replace(text, m =>
        {
            string category = string.Equals(m.Groups["noun"].Value, planetNoun, StringComparison.OrdinalIgnoreCase) ? "Planet" : "Moon";
            if (typeByName.TryGetValue(m.Groups["type"].Value, out int id) && table.TryGetValue((category, id), out string full))
            {
                Note($"in text [{m.Value}] -> [{full}]");
                return full;
            }
            return m.Value;
        });
    }

    /// <summary>The nouns and the game's type names (translated by Data), rebuilt when the type list changes.</summary>
    private static bool EnsureTypes()
    {
        planetNoun ??= TextResolver.GetText("Planet");
        moonNoun ??= TextResolver.GetText("Moon");
        var types = Galaxy.OrbTypesStatic;
        if (types == null || string.IsNullOrEmpty(planetNoun) || string.IsNullOrEmpty(moonNoun))
        {
            return false;
        }
        if (typeByName == null || types.Count != typeCount)
        {
            var map = new Dictionary<string, int>();
            foreach (var t in types)
            {
                if (t?.Name != null)
                {
                    map.TryAdd(t.Name, t.OrbTypeId);
                }
            }
            typeByName = map;
            typeCount = types.Count;
        }
        return typeByName.Count > 0;
    }

    private static string planetNoun, moonNoun;
    private static Dictionary<string, int> typeByName;
    private static int typeCount = -1;

    private static void DrawTextPrefix(ref string text)
    {
        text = Unknowns.Fix(text);   // "Estrela Desconhecido" -> "Estrela Desconhecida", in any drawn text
        if (text == null || text.Length > 60 || text.Length < 4)
        {
            return;
        }
        try
        {
            if (!EnsureTypes())
            {
                return;
            }
            string category = text.EndsWith(" " + planetNoun, StringComparison.Ordinal) ? "Planet"
                : text.EndsWith(" " + moonNoun, StringComparison.Ordinal) ? "Moon" : null;
            if (category == null)
            {
                return;
            }
            string noun = category == "Planet" ? planetNoun : moonNoun;
            string typeName = text.Substring(0, text.Length - noun.Length - 1);
            if (typeByName.TryGetValue(typeName, out int id) && table.TryGetValue((category, id), out string full))
            {
                Note($"drawn [{text}] -> [{full}]");
                text = full;
            }
        }
        catch
        {
        }
    }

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
