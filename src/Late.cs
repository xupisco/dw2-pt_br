using DistantWorlds2;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// What used to run at the end of Init, "in case the game loaded its data before the mod started", now runs on the
/// game's own thread at its first update. Init runs on the mod launcher's thread while the game is still mounting the
/// Workshop mods' folders; reading Galaxy.HintText there ran the Galaxy type initializer (LoadStaticBaseData, which
/// lists the data files) on that thread, and the game's GetVfsSteamMod (ConcurrentDictionary.GetOrAdd) mounted the
/// same mods twice: "already exists" in SessionLog.txt and Workshop bundles lost at random (found 2026-12-21).
/// </summary>
internal static class Late
{
    private static bool done;

    public static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(DWGame), "Update"),
            postfix: new HarmonyMethod(typeof(Late), nameof(AfterUpdate)));
    }

    private static void AfterUpdate()
    {
        try
        {
            ModTexts.Check();
        }
        catch (Exception e)
        {
            Log.Error("Texts of other mods failed: " + e);
        }
        try
        {
            CommsLines.Check();
        }
        catch (Exception e)
        {
            Log.Error("Comms lines stay in English: " + e);
        }
        if (done)
        {
            return;
        }
        done = true;
        try
        {
            Extras.TranslateHints();
        }
        catch (Exception e)
        {
            Log.Error("Hints at first update failed: " + e);
        }
        try
        {
            Data.ApplyNow();
        }
        catch (Exception e)
        {
            Log.Error("Data at first update failed: " + e);
        }
    }
}
