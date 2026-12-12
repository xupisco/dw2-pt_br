using System.Text.Json;
using System.Text.RegularExpressions;
using DistantWorlds.Types;

namespace DW2PtBr;

/// <summary>
/// Names that game events give the facilities they build ("Ancient Human City Ruins" at the Humans' home colony),
/// from GameEvents*.xml (BuildFacility > GeneratedItemName). Kept on the facility and saved with the game, and used
/// in the event's message when it triggers ("No {0}, fizemos uma descoberta curiosa"). Translated on every planet's
/// facilities at the same moments as the rest of the data, and put back in English before a save (Data.Apply).
/// The list leaves out the names an event looks up later (ActionLocationItemName), which must stay as the event has them.
/// </summary>
internal static class FacilityNames
{
    private static readonly Dictionary<string, string> forward = new();
    private static readonly Dictionary<string, string> back = new();
    private static readonly Dictionary<string, string> inMessages = new();
    private static Regex inMessagesPattern;

    public static void Load(string path)
    {
        if (!File.Exists(path))
        {
            Log.Warn("Facility names not found: " + path);
            return;
        }
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var p in doc.RootElement.EnumerateObject())
        {
            if (p.Name == "inMessages" && p.Value.ValueKind == JsonValueKind.Object)
            {
                foreach (var m in p.Value.EnumerateObject())
                {
                    inMessages[m.Name] = Core.Mark ? "^" + m.Value.GetString() : m.Value.GetString();
                }
                continue;
            }
            if (p.Name.StartsWith('_') || p.Value.ValueKind != JsonValueKind.String)
            {
                continue;
            }
            string pt = Core.Mark ? "^" + p.Value.GetString() : p.Value.GetString();
            forward[p.Name] = pt;
            back[pt] = p.Name;
        }
        if (inMessages.Count > 0)
        {
            string names = string.Join("|", inMessages.Keys.OrderByDescending(n => n.Length).Select(Regex.Escape));
            inMessagesPattern = new Regex($@"(?<![\w'])(?:{names})(?![\w'])", RegexOptions.CultureInvariant);
        }
        Log.Info($"Facility names: {forward.Count}, in messages only: {inMessages.Count}");
    }

    /// <summary>
    /// The names an event looks up later, translated in a message's text only: the facility itself keeps the
    /// English, or the event would not find its place. "Descobrimos Buried Ancient Battleship" (Leandro, 2026-12-12).
    /// </summary>
    public static string FixInMessage(string text)
    {
        if (string.IsNullOrEmpty(text) || inMessagesPattern == null)
        {
            return text;
        }
        return inMessagesPattern.Replace(text, m => inMessages.TryGetValue(m.Value, out string pt) ? pt : m.Value);
    }

    /// <summary>Returns how many names changed. Called under Data's lock.</summary>
    public static int Apply(Galaxy galaxy, bool toPortuguese)
    {
        if (galaxy == null || forward.Count == 0)
        {
            return 0;
        }
        var map = toPortuguese ? forward : back;
        int changed = 0;
        foreach (var orb in galaxy.Orbs?.ToArray() ?? Array.Empty<Orb>())
        {
            foreach (var facility in orb?.Facilities?.ToArray() ?? Array.Empty<PlanetaryFacility>())
            {
                if (facility?.Name is { } name && map.TryGetValue(name, out string other))
                {
                    facility.Name = other;
                    changed++;
                }
            }
        }
        return changed;
    }
}
