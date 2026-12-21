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
        // The controls' own text methods (DWControl.DrawText..., SelectionPanel.DrawTextWithHotspot), by the names
        // of their string parameters.
        int controls = 0;
        foreach (var type in new[] { typeof(DistantWorlds.UI.DWControl), typeof(DistantWorlds.UI.SelectionPanel) })
        {
            foreach (var m in AccessTools.GetDeclaredMethods(type))
            {
                if (m.IsStatic || m.IsAbstract || !m.Name.StartsWith("DrawText", StringComparison.Ordinal))
                {
                    continue;
                }
                var names = m.GetParameters().Where(p => p.ParameterType == typeof(string) || p.ParameterType == typeof(string[]))
                    .Select(p => p.Name).ToHashSet();
                string prefix = m.GetParameters().Any(p => p.Name == "text" && p.ParameterType == typeof(string[])) ? nameof(SpacedPrefix)
                    : names.SetEquals(new[] { "text", "hotspotText" }) ? nameof(HotspotTextPrefix)
                    : names.SetEquals(new[] { "text" }) ? nameof(ControlTextPrefix)
                    : names.SetEquals(new[] { "leftAlignedText", "rightAlignedText" }) ? nameof(LeftRightPrefix)
                    : names.SetEquals(new[] { "leftAlignedText", "centerAlignedText", "rightAlignedText" }) ? nameof(LeftCenterRightPrefix)
                    : null;
                if (prefix == null)
                {
                    Log.Warn($"Orb type texts: {type.Name}.{m.Name} not watched (string parameters: {string.Join(", ", names)})");
                    continue;
                }
                harmony.Patch(m, prefix: new HarmonyMethod(typeof(OrbNames), prefix));
                controls++;
            }
        }
        Log.Info($"Orb type texts: {controls} control text methods watched");
        // Messages build the type inline too, with the noun in lower case: "(Frozen Ice planet)" in the ruins
        // message came out "(Gelo Congelado planeta)" (Leandro, 2026-12-04). Fixed once, as the message is made.
        int ctors = 0;
        foreach (var c in AccessTools.GetDeclaredConstructors(typeof(EmpireMessage)).Where(c => !c.IsStatic && c.GetParameters().Length > 0))
        {
            harmony.Patch(c, postfix: new HarmonyMethod(typeof(OrbNames), nameof(MessagePostfix)));
            ctors++;
        }
        // The ruins message comes by neither constructor: its "(Carbonáceo planeta)" was never fixed (Leandro,
        // 2026-12-12). Also fixed as a message goes into an empire's list, whichever way it was made.
        harmony.Patch(AccessTools.Method(typeof(EmpireMessageList), nameof(EmpireMessageList.AddSafely)),
            prefix: new HarmonyMethod(typeof(OrbNames), nameof(AddPrefix)));
        // SendMessageToEmpire has nine overloads; this is the one handed a finished message.
        harmony.Patch(AccessTools.Method(typeof(Empire), nameof(Empire.SendMessageToEmpire), new[] { typeof(Empire), typeof(EmpireMessage) }),
            prefix: new HarmonyMethod(typeof(OrbNames), nameof(AddPrefix)));
        Log.Info($"Orb type texts: {ctors} message constructors watched, and the message lists");
    }

    private static Regex inText;
    private static int inTextCount = -1;

    private static void MessagePostfix(EmpireMessage __instance) => FixMessage(__instance);

    private static void AddPrefix(EmpireMessage message) => FixMessage(message);

    /// <summary>The type of planet in the noun's order and the looked-up facility names, in a message's title and text.</summary>
    private static void FixMessage(EmpireMessage message)
    {
        if (message == null)
        {
            return;
        }
        try
        {
            message.Title = FacilityNames.FixInMessage(FixInText(message.Title));
            message.Text = FacilityNames.FixInMessage(FixInText(message.Text));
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

    private static void DrawTextPrefix(ref string text) => text = FixDrawn(text, "drawn");

    // The game's controls draw some text through their own methods, not DrawingHelper's: the selected planet's
    // panel (SelectionPanel.RenderOrb) draws its type line as a hotspot that opens the Galactopedia, and it read
    // "Floresta Lua" (Leandro, 2026-12-05). The same fixes, on the text and on the hotspot's hover text.
    private static void ControlTextPrefix(ref string text) => text = FixDrawn(text, "control");

    private static void HotspotTextPrefix(ref string text, ref string hotspotText)
    {
        text = FixDrawn(text, "hotspot");
        hotspotText = FixDrawn(hotspotText, "hotspot tip");
    }

    private static void LeftRightPrefix(ref string leftAlignedText, ref string rightAlignedText)
    {
        leftAlignedText = FixDrawn(leftAlignedText, "control");
        rightAlignedText = FixDrawn(rightAlignedText, "control");
    }

    private static void LeftCenterRightPrefix(ref string leftAlignedText, ref string centerAlignedText, ref string rightAlignedText)
    {
        leftAlignedText = FixDrawn(leftAlignedText, "control");
        centerAlignedText = FixDrawn(centerAlignedText, "control");
        rightAlignedText = FixDrawn(rightAlignedText, "control");
    }

    private static void SpacedPrefix(string[] text)
    {
        if (text == null)
        {
            return;
        }
        for (int i = 0; i < text.Length; i++)
        {
            text[i] = FixDrawn(text[i], "control");
        }
    }

    /// <summary>
    /// The fixes for a text about to be drawn: "Estrela Desconhecido" -> "Estrela Desconhecida", and a text that
    /// is a known type plus the noun ("Floresta Lua") -> the full text ("Lua Florestal"), or the noun moved to the
    /// front for a type missing from the table.
    /// </summary>
    public static string FixDrawn(string text, string where)
    {
        text = Unknowns.Fix(DrawnTexts.Fix(text));
        if (text == null || text.Length > 60 || text.Length < 4)
        {
            return text;
        }
        try
        {
            if (!EnsureTypes())
            {
                return text;
            }
            string category = text.EndsWith(" " + planetNoun, StringComparison.Ordinal) ? "Planet"
                : text.EndsWith(" " + moonNoun, StringComparison.Ordinal) ? "Moon" : null;
            if (category == null)
            {
                return text;
            }
            string noun = category == "Planet" ? planetNoun : moonNoun;
            string typeName = text.Substring(0, text.Length - noun.Length - 1);
            if (!typeByName.TryGetValue(typeName, out int id))
            {
                return text;
            }
            string full = table.TryGetValue((category, id), out string found) ? found : noun + " " + typeName;
            Note($"{where} [{text}] -> [{full}]");
            return full;
        }
        catch
        {
            return text;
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
