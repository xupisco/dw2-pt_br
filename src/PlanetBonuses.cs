using System.Text.Json;
using System.Text.RegularExpressions;
using DistantWorlds.Types;

namespace DW2PtBr;

/// <summary>
/// Names of planet bonuses ("Lofty Mountain Ranges" beside a planet's type). Each orb type lists them, with no id,
/// in CommonBonuses > BonusRange > Descriptions ({0} = the planet's name); making a planet copies one to its bonus
/// (Bonus.Description), which is saved with the game. Translated in the orb types and on every planet's bonuses at
/// the same moments as the rest of the data, and put back in English before a save (Data.Apply).
/// </summary>
internal static class PlanetBonuses
{
    private static readonly Dictionary<string, string> forward = new();
    private static readonly Dictionary<string, string> back = new();
    /// <summary>The templates with {0}, as filled on a planet: "Great Caverns of Old Terra".</summary>
    private static readonly List<(Regex Pattern, string Replacement)> forwardFilled = new();
    private static readonly List<(Regex Pattern, string Replacement)> backFilled = new();

    public static void Load(string path)
    {
        if (!File.Exists(path))
        {
            Log.Warn("Planet bonus names not found: " + path);
            return;
        }
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var p in doc.RootElement.EnumerateObject())
        {
            if (p.Name.StartsWith('_') || p.Value.ValueKind != JsonValueKind.String)
            {
                continue;
            }
            string en = p.Name, pt = p.Value.GetString();
            if (Core.Mark)
            {
                pt = "^" + pt;
            }
            forward[en] = pt;
            back[pt] = en;
            if (en.Contains("{0}") && pt.Contains("{0}"))
            {
                forwardFilled.Add((Template(en), pt.Replace("$", "$$").Replace("{0}", "${name}")));
                backFilled.Add((Template(pt), en.Replace("$", "$$").Replace("{0}", "${name}")));
            }
        }
        Log.Info($"Planet bonus names: {forward.Count} ({forwardFilled.Count} with the planet's name)");
    }

    private static Regex Template(string text) =>
        new("^" + Regex.Escape(text).Replace(@"\{0}", "(?<name>.+)") + "$", RegexOptions.CultureInvariant);

    private static string Convert(string text, bool toPortuguese)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }
        if ((toPortuguese ? forward : back).TryGetValue(text, out string other))
        {
            return other;
        }
        foreach (var (pattern, replacement) in toPortuguese ? forwardFilled : backFilled)
        {
            if (pattern.IsMatch(text))
            {
                return pattern.Replace(text, replacement);
            }
        }
        return null;
    }

    /// <summary>Returns how many texts changed. Called under Data's lock.</summary>
    public static int Apply(Galaxy galaxy, bool toPortuguese)
    {
        if (forward.Count == 0)
        {
            return 0;
        }
        int changed = 0;
        void Types(OrbTypeList types)
        {
            foreach (var type in types?.ToArray() ?? Array.Empty<OrbType>())
            {
                foreach (var range in type?.CommonBonuses?.ToArray() ?? Array.Empty<BonusRange>())
                {
                    var names = range?.Descriptions;
                    for (int i = 0; names != null && i < names.Count; i++)
                    {
                        if (Convert(names[i], toPortuguese) is { } text)
                        {
                            names[i] = text;
                            changed++;
                        }
                    }
                }
            }
        }
        Types(Galaxy.OrbTypesStatic);
        if (galaxy != null)
        {
            if (!ReferenceEquals(galaxy.OrbTypes, Galaxy.OrbTypesStatic))
            {
                Types(galaxy.OrbTypes);
            }
            foreach (var orb in galaxy.Orbs?.ToArray() ?? Array.Empty<Orb>())
            {
                foreach (var bonus in orb?.Bonuses?.ToArray() ?? Array.Empty<Bonus>())
                {
                    if (bonus != null && Convert(bonus.Description, toPortuguese) is { } text)
                    {
                        bonus.Description = text;
                        changed++;
                    }
                }
            }
        }
        return changed;
    }
}
