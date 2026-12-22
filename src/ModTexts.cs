using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// Texts other mods write in English in their code, with no translation of their own (Settings Keeper and Music Box
/// have one: translations\pt-BR). The string literals of the listed methods are swapped as the method is patched, so
/// the numbers and names the mod puts between them stay, and it measures the Portuguese text. A literal or method a
/// new version no longer has is logged and stays in English. Nothing happens without the mod.
///
/// Refreshed Galaxy and Overlays (DW2R-Galaxy-View, Workshop 3840104109, read from 1.0.25 on 2026-12-21): the builds
/// that do not fit a panel's row ("+42 more", with the list as its tooltip) and a station's queue.
/// </summary>
internal static class ModTexts
{
    private sealed record Entry(string Type, string Method, Dictionary<string, string> Texts);

    private const string GalaxyView = "DW2R-Galaxy-View";
    private const string BuildScreen = "DW2R_Galaxy_View.Stars.BuildScreenSymbolsFeature";

    private static readonly Dictionary<string, Entry[]> mods = new()
    {
        [GalaxyView] = new Entry[]
        {
            new(BuildScreen, "MoreText", new() { [" more"] = "" }),
            new(BuildScreen, "HiddenTip", new()
            {
                ["[B]"] = "[B]Mais ",
                [" more build[/B]"] = " construção[/B]",
                [" more builds[/B]"] = " construções[/B]",
                ["\n... and "] = "\n... e mais ",
                [" more designs"] = " projetos",
            }),
            new(BuildScreen + "+SelectionPanel_DrawItemLists", "Postfix", new()
            {
                ["Click to open the construction yards"] = "Clique para abrir os estaleiros",
            }),
            new("DW2R_Galaxy_View.Stars.SystemBadgesFeature", "AddBuildLines", new()
            {
                [" more in the queue"] = " na fila",
            }),
        },
    };

    private static readonly Dictionary<MethodBase, Dictionary<string, string>> swaps = new();
    private static readonly HashSet<string> done = new();
    private static volatile bool look;

    public static void Install()
    {
        AppDomain.CurrentDomain.AssemblyLoad += (_, e) =>
        {
            if (mods.ContainsKey(e.LoadedAssembly.GetName().Name ?? ""))
            {
                look = true;
            }
        };
        look = true;
    }

    /// <summary>On the game's thread, every update; only does something after one of the mods was loaded.</summary>
    public static void Check()
    {
        if (!look)
        {
            return;
        }
        look = false;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            string name = assembly.GetName().Name ?? "";
            if (mods.TryGetValue(name, out var entries) && done.Add(name))
            {
                Apply(assembly, name, entries);
            }
        }
    }

    private static void Apply(Assembly assembly, string name, Entry[] entries)
    {
        var harmony = new Harmony("dw2ptbr.modtexts");
        int count = 0;
        foreach (var entry in entries)
        {
            try
            {
                var type = assembly.GetType(entry.Type) ?? throw new TypeLoadException(entry.Type);
                var method = AccessTools.DeclaredMethod(type, entry.Method) ?? throw new MissingMethodException(entry.Type, entry.Method);
                swaps[method] = entry.Texts;
                harmony.Patch(method, transpiler: new HarmonyMethod(typeof(ModTexts), nameof(Swap)));
                count++;
            }
            catch (Exception e)
            {
                Log.Warn($"{name}: {entry.Method} stays in English: {e.Message}");
            }
        }
        Log.Info($"Texts of {name} {assembly.GetName().Version}: {count} of {entries.Length} methods translated.");
    }

    private static IEnumerable<CodeInstruction> Swap(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var texts = swaps[original];
        var missing = new HashSet<string>(texts.Keys);
        foreach (var c in instructions)
        {
            if (c.opcode == OpCodes.Ldstr && c.operand is string english && texts.TryGetValue(english, out var pt))
            {
                c.operand = pt;
                missing.Remove(english);
            }
            yield return c;
        }
        foreach (var english in missing)
        {
            Log.Warn($"{original.DeclaringType?.Name}.{original.Name}: \"{english.Trim()}\" not found.");
        }
    }
}
