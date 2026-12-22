using System.Text.Json;
using DistantWorlds2;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>Entry point for the game's own mod loader (mod.json mainClass).</summary>
public class Mod
{
    public Mod(DWGame game) => Core.Init("game mod loader");
}

/// <summary>Entry point for the DW2 Mod Launcher.</summary>
public static class Entry
{
    public static void InitWithOptions(string json) => Core.Init("mod launcher");

    public static void Init() => Core.Init("mod launcher");
}

internal static class Core
{
    private static bool initialized;

    public static string ModDir { get; private set; }
    public static string OutDir { get; private set; }

    /// <summary>Development only (ptbr.json "mark"): prefix translated text with ^ and English fallbacks with ~.</summary>
    public static bool Mark { get; private set; }

    /// <summary>Development only (ptbr.json "watch": ["Return", ...]): log which game code asks for these keys.</summary>
    public static HashSet<string> Watch { get; } = new();

    /// <summary>Development only (ptbr.json "pick": true): the text picker (Picker.cs).</summary>
    public static bool Pick { get; private set; }

    public static string Version => typeof(Core).Assembly.GetName().Version?.ToString(3) ?? "?";

    public static void Init(string via)
    {
        if (initialized)
        {
            return;
        }
        initialized = true;

        string gameDir = Path.GetDirectoryName(typeof(DWGame).Assembly.Location) ?? AppContext.BaseDirectory;
        string location = typeof(Core).Assembly.Location;
        ModDir = string.IsNullOrEmpty(location) ? Path.Combine(gameDir, "mods", "DW2PtBr") : Path.GetDirectoryName(location);
        OutDir = Path.Combine(gameDir, "data", "Logs", "DW2PtBr");
        Directory.CreateDirectory(OutDir);
        Log.Start(Path.Combine(OutDir, "DW2PtBr.log"));
        Log.Info($"DW2 PtBr {Version} starting (via {via}). Mod folder: {ModDir}");

        LoadConfig();
        try
        {
            Text.Load(Path.Combine(ModDir, "text", "GameText.pt-BR.txt"), Path.Combine(ModDir, "text", "GameText.pt-BR.overrides.txt"));
            var harmony = new Harmony("dw2ptbr.text");
            Text.Install(harmony);
            Log.Info("Installed: text");
        }
        catch (Exception e)
        {
            Log.Error("Text failed to install: " + e);
        }
        try
        {
            Extras.Load(Path.Combine(ModDir, "text"));
            Extras.Install(new Harmony("dw2ptbr.extras"));
            Log.Info("Installed: hints, dialog, Galactopedia, tours");
        }
        catch (Exception e)
        {
            Log.Error("Extras failed to install: " + e);
        }
        try
        {
            DrawnTexts.Load(Path.Combine(ModDir, "text", "Drawn.pt-BR.txt"));
            OrbNames.Load(Path.Combine(ModDir, "text", "OrbTypeDescription.json"));
            OrbNames.Install(new Harmony("dw2ptbr.orbnames"));
            Log.Info("Installed: orb type texts");
        }
        catch (Exception e)
        {
            Log.Error("Orb type texts failed to install: " + e);
        }
        try
        {
            Ordinals.Install(new Harmony("dw2ptbr.ordinals"));
            Unknowns.Install(new Harmony("dw2ptbr.unknowns"));
            Tours.Install(new Harmony("dw2ptbr.tours"));
            ShortLabels.Install(new Harmony("dw2ptbr.shortlabels"));
            Intro.Install(new Harmony("dw2ptbr.intro"));
            Sorting.Install(new Harmony("dw2ptbr.sorting"));
            Log.Info("Installed: ordinals, unknowns, tours, short labels, intro, sorting");
        }
        catch (Exception e)
        {
            Log.Error("Ordinals failed to install: " + e);
        }
        try
        {
            Data.Load(Path.Combine(ModDir, "text", "data"));
            PlanetBonuses.Load(Path.Combine(ModDir, "text", "PlanetBonuses.json"));
            FacilityNames.Load(Path.Combine(ModDir, "text", "FacilityNames.json"));
            RuinLocations.Load(Path.Combine(ModDir, "text", "RuinLocations.json"));
            Data.Install(new Harmony("dw2ptbr.data"));
            Log.Info("Installed: data");
            // Hints and data already loaded are translated at the game's first update, not here: see Late.
            Late.Install(new Harmony("dw2ptbr.late"));
            ModTexts.Install();
            CommsLines.Install();
        }
        catch (Exception e)
        {
            Log.Error("Data failed to install: " + e);
        }
        if (Pick)
        {
            try
            {
                Picker.Install(new Harmony("dw2ptbr.picker"));
            }
            catch (Exception e)
            {
                Log.Error("Picker failed to install: " + e);
            }
        }
    }

    /// <summary>ptbr.json next to the log (never in the mod folder, which is published whole).</summary>
    private static void LoadConfig()
    {
        string path = Path.Combine(OutDir, "ptbr.json");
        if (!File.Exists(path))
        {
            return;
        }
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (doc.RootElement.TryGetProperty("mark", out var mark) && mark.ValueKind == JsonValueKind.True)
            {
                Mark = true;
            }
            if (doc.RootElement.TryGetProperty("watch", out var watch) && watch.ValueKind == JsonValueKind.Array)
            {
                foreach (var key in watch.EnumerateArray())
                {
                    if (key.ValueKind == JsonValueKind.String)
                    {
                        Watch.Add(key.GetString());
                    }
                }
            }
            if (doc.RootElement.TryGetProperty("pick", out var pick) && pick.ValueKind == JsonValueKind.True)
            {
                Pick = true;
            }
            Log.Info($"ptbr.json: mark {Mark}, watch [{string.Join(", ", Watch)}], pick {Pick}");
        }
        catch (Exception e)
        {
            Log.Error("ptbr.json could not be read: " + e.Message);
        }
    }
}
