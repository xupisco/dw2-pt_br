using System.Text.Json;
using DistantWorlds.Types;

namespace DW2PtBr;

/// <summary>
/// Where a planet's ruins stand ("lie deep in a dense forest"). Each orb type lists the phrases, with no id, in
/// RuinLocationDescriptions; making ruins draws one into their description (PlanetaryFacility.Description), saved
/// with the game and shown when they are found: "Surveying from orbit indicates that" + "the ruins" + the phrase.
/// The game's method that puts the description together cannot be read, so on a facility the phrase is looked for
/// inside the description, whatever comes before it. Translated in the orb types and on every planet's facilities
/// at the same moments as the rest of the data, and put back in English before a save (Data.Apply).
/// </summary>
internal static class RuinLocations
{
    private static readonly Dictionary<string, string> forward = new();
    private static readonly Dictionary<string, string> back = new();
    /// <summary>Longest first: a phrase is never taken for the start of a longer one.</summary>
    private static (string From, string To)[] forwardByLength = Array.Empty<(string, string)>();
    private static (string From, string To)[] backByLength = Array.Empty<(string, string)>();

    public static void Load(string path)
    {
        if (!File.Exists(path))
        {
            Log.Warn("Ruin locations not found: " + path);
            return;
        }
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var p in doc.RootElement.EnumerateObject())
        {
            if (p.Name.StartsWith('_') || p.Value.ValueKind != JsonValueKind.String)
            {
                continue;
            }
            string pt = Core.Mark ? "^" + p.Value.GetString() : p.Value.GetString();
            forward[p.Name] = pt;
            back[pt] = p.Name;
        }
        forwardByLength = forward.OrderByDescending(x => x.Key.Length).Select(x => (x.Key, x.Value)).ToArray();
        backByLength = back.OrderByDescending(x => x.Key.Length).Select(x => (x.Key, x.Value)).ToArray();
        Log.Info($"Ruin locations: {forward.Count}");
    }

    /// <summary>Returns how many texts changed. Called under Data's lock.</summary>
    public static int Apply(Galaxy galaxy, bool toPortuguese)
    {
        if (forward.Count == 0)
        {
            return 0;
        }
        var map = toPortuguese ? forward : back;
        var phrases = toPortuguese ? forwardByLength : backByLength;
        int changed = 0;
        void Types(OrbTypeList types)
        {
            foreach (var type in types?.ToArray() ?? Array.Empty<OrbType>())
            {
                var list = type?.RuinLocationDescriptions;
                for (int i = 0; list != null && i < list.Count; i++)
                {
                    if (list[i] != null && map.TryGetValue(list[i], out string other))
                    {
                        list[i] = other;
                        changed++;
                    }
                }
            }
        }
        Types(Galaxy.OrbTypesStatic);
        if (galaxy == null)
        {
            return changed;
        }
        if (!ReferenceEquals(galaxy.OrbTypes, Galaxy.OrbTypesStatic))
        {
            Types(galaxy.OrbTypes);
        }
        foreach (var orb in galaxy.Orbs?.ToArray() ?? Array.Empty<Orb>())
        {
            foreach (var facility in orb?.Facilities?.ToArray() ?? Array.Empty<PlanetaryFacility>())
            {
                string text = facility?.Description;
                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }
                foreach (var (from, to) in phrases)
                {
                    int at = text.IndexOf(from, StringComparison.Ordinal);
                    if (at >= 0)
                    {
                        facility.Description = text.Substring(0, at) + to + text.Substring(at + from.Length);
                        changed++;
                        break;
                    }
                }
            }
        }
        return changed;
    }
}
