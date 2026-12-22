using System.Reflection;
using System.Text;
using DistantWorlds.Types;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// Refreshed Comms (DW2R-Comms, Workshop 3860066890, read from 0.6.2 on 2026-12-22): what ships say, in Portuguese.
/// The mod only reads its own lines\ folder, which Steam replaces. Files with the same names in the folder "comms"
/// next to our log are read instead of its English ones, and a line of ours is filled by CommsFill; the packs we do
/// not have stay in English, filled by the mod. Prototype: the translated lines are neither in this repository nor in
/// the published mod (its author has not allowed it yet), and without the folder nothing is patched.
/// </summary>
internal static class CommsLines
{
    private const string AssemblyName = "DW2R-Comms";

    private static readonly HashSet<string> ours = new(StringComparer.Ordinal);
    private static string folder;
    private static volatile bool look;

    public static void Install()
    {
        folder = Path.Combine(Core.OutDir, "comms");
        if (!Directory.Exists(folder) || Directory.GetFiles(folder, "*.txt").Length == 0)
        {
            return;
        }
        AppDomain.CurrentDomain.AssemblyLoad += (_, e) =>
        {
            if (e.LoadedAssembly.GetName().Name == AssemblyName)
            {
                look = true;
            }
        };
        look = true;
    }

    /// <summary>On the game's thread, every update; only does something until the mod has read its lines.</summary>
    public static void Check()
    {
        if (!look)
        {
            return;
        }
        try
        {
            Apply();
        }
        catch
        {
            look = false;
            throw;
        }
    }

    private static void Apply()
    {
        var assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == AssemblyName);
        if (assembly == null)
        {
            look = false;
            return;
        }
        var comms = assembly.GetType("DW2R_Comms.Comms.Comms", throwOnError: true);
        var bank = AccessTools.Property(comms, "Bank") ?? throw new MissingMemberException("Comms.Bank");
        var director = AccessTools.Property(comms, "Director")?.GetValue(null);
        if (bank.GetValue(null) == null || director == null)
        {
            return;   // Not started yet.
        }
        look = false;

        // Everything is looked up before anything is patched: a version that changed stays whole, in English.
        var type = assembly.GetType("DW2R_Comms.Lines.LineBank", throwOnError: true);
        var loadFile = AccessTools.DeclaredMethod(type, "LoadFile", new[] { typeof(string) }) ?? throw new MissingMethodException("LineBank.LoadFile");
        var fill = AccessTools.DeclaredMethod(type, "Fill") ?? throw new MissingMethodException("LineBank.Fill");
        var load = AccessTools.DeclaredMethod(type, "Load", new[] { typeof(string), typeof(string) }) ?? throw new MissingMethodException("LineBank.Load");
        var directorBank = AccessTools.DeclaredField(director.GetType(), "bank") ?? throw new MissingFieldException("Director.bank");
        var tagged = AccessTools.DeclaredMethod(assembly.GetType("DW2R_Comms.Comms.Detector", throwOnError: true), "Tagged", new[] { typeof(string), typeof(string) })
            ?? throw new MissingMethodException("Detector.Tagged");
        string lines = Path.Combine(Path.GetDirectoryName(assembly.Location) ?? "", "lines");

        foreach (string file in Directory.GetFiles(folder, "*.txt"))
        {
            foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (line.StartsWith('[') && line.IndexOf(']') is int end and > 1 && int.TryParse(line.AsSpan(1, end - 1), out _))
                {
                    line = line.Substring(end + 1).Trim();
                }
                ours.Add(line);
            }
        }
        CommsFill.Orb = v => Intro.Orb(v.Replace(" planet", " planeta").Replace(" moon", " lua"), definite: false);

        var harmony = new Harmony("dw2ptbr.comms");
        harmony.Patch(loadFile, prefix: new HarmonyMethod(typeof(CommsLines), nameof(LoadFilePrefix)));
        harmony.Patch(fill, prefix: new HarmonyMethod(typeof(CommsLines), nameof(FillPrefix)));
        harmony.Patch(tagged, postfix: new HarmonyMethod(typeof(CommsLines), nameof(TaggedPostfix)));
        object loaded = load.Invoke(null, new object[] { lines, "en" });
        if ((int)AccessTools.Property(type, "PackCount").GetValue(loaded) == 0)
        {
            throw new InvalidOperationException("no lines read from " + lines);
        }
        directorBank.SetValue(director, loaded);
        bank.SetValue(null, loaded);
        AddHabitable(assembly);
        Log.Info($"Comms {assembly.GetName().Version}: {AccessTools.Property(type, "LineCount").GetValue(loaded)} lines, Portuguese files: {string.Join(", ", Directory.GetFiles(folder, "*.txt").Select(Path.GetFileName))}");
    }

    private static void LoadFilePrefix(ref string path)
    {
        string mine = Path.Combine(folder, Path.GetFileName(path));
        if (File.Exists(mine))
        {
            path = mine;
        }
    }

    private static bool FillPrefix(string text, IReadOnlyDictionary<string, string> values, ref string __result)
    {
        if (text == null || !ours.Contains(text))
        {
            return true;
        }
        try
        {
            __result = CommsFill.Fill(text, values);
            return false;
        }
        catch (Exception e)
        {
            Log.Error($"Comms line \"{text}\": {e.Message}");
            return true;
        }
    }

    /// <summary>The mod cuts a discovery's bonus at " from ", which our text writes " de ".</summary>
    private static void TaggedPostfix(string tag, ref string __result)
    {
        if (tag == "BONUS" && __result != null)
        {
            __result = CommsFill.SplitBonus(__result, Text.PtOf("BonusType "));
        }
    }

    /// <summary>The mod finds livable worlds by the English type names, which this mod translates.</summary>
    private static void AddHabitable(Assembly assembly)
    {
        var idle = assembly.GetType("DW2R_Comms.Comms.Idle");
        if (idle != null && AccessTools.DeclaredField(idle, "Habitable")?.GetValue(null) is HashSet<string> habitable)
        {
            habitable.UnionWith(new[]
            {
                "Oceânico", "Oceano Profundo", "Floresta", "Pradaria", "Manguezal", "Pântano Lamacento", "Savana Desértica", "Tundra Gelada",
                "Deserto Arenoso",
            });
        }
    }
}
