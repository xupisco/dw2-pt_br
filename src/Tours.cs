using DistantWorlds.Types;
using DistantWorlds.UI;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// The tours the player has seen are kept by name (UserInterfaceController.TourItemsSeen). With the translation on,
/// the "a tour is available" hint for the Diplomacy screen kept coming back after the tour was taken to its end and
/// even after "Disable all tours" (2026-11-30): one side of that check seems to use the screen's name as shown
/// ("Diplomacia") and the other the tour's own ("Diplomacy"). The bodies are protected, so: every name in the list
/// is kept in both languages (whichever side compares, it finds it), and the calls involved are logged once each,
/// to see which side it is.
/// </summary>
internal static class Tours
{
    private static readonly HashSet<string> logged = new();
    private static int lastCount = -1;

    public static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(UserInterfaceController), nameof(UserInterfaceController.CheckShowTour)),
            prefix: new HarmonyMethod(typeof(Tours), nameof(BeforeCheck)), postfix: new HarmonyMethod(typeof(Tours), nameof(AfterCheck)));
        foreach (var hide in AccessTools.GetDeclaredMethods(typeof(UserInterfaceController)).Where(m => m.Name == nameof(UserInterfaceController.HideTourDialog)))
        {
            harmony.Patch(hide, postfix: new HarmonyMethod(typeof(Tours), nameof(Both)));
        }
        harmony.Patch(AccessTools.Method(typeof(TourItem), nameof(TourItem.ResolveTourTitle)),
            postfix: new HarmonyMethod(typeof(Tours), nameof(AfterResolve)));
        harmony.Patch(AccessTools.Method(typeof(TourItemList), nameof(TourItemList.GetByTitle)),
            postfix: new HarmonyMethod(typeof(Tours), nameof(AfterGetByTitle)));
    }

    /// <summary>Every seen tour's name also in the other language.</summary>
    private static void Both()
    {
        try
        {
            var seen = UserInterfaceController.TourItemsSeen;
            // Only when the list changed (the check may run every frame; the way back walks the whole text table).
            if (seen == null || seen.Count == lastCount)
            {
                return;
            }
            var add = new List<string>();
            foreach (string name in seen.ToList())
            {
                if (Text.Pt(name) is { } pt && !seen.Contains(pt))
                {
                    add.Add(pt);
                }
                foreach (string key in Text.KeysOf(name))
                {
                    if (!seen.Contains(key))
                    {
                        add.Add(key);
                    }
                }
            }
            foreach (string name in add.Distinct())
            {
                seen.Add(name);
            }
            lastCount = seen.Count;
            Once($"seen [{string.Join(", ", seen)}]" + (add.Count > 0 ? $" (added {string.Join(", ", add.Distinct())})" : ""));
        }
        catch (Exception e)
        {
            Once("tours seen: " + e.Message);
        }
    }

    private static void BeforeCheck() => Both();

    private static void AfterCheck(string tourItemTitle, bool __result) => Once($"CheckShowTour [{tourItemTitle}] -> {__result}");

    private static void AfterResolve(DrawDetailType drawType, string __result) => Once($"ResolveTourTitle {drawType} -> [{__result}]");

    private static void AfterGetByTitle(string title, TourItem __result) => Once($"GetByTitle [{title}] -> {(__result == null ? "none" : "[" + __result.Title + "]")}");

    private static void Once(string line)
    {
        lock (logged)
        {
            if (logged.Count < 200 && logged.Add(line))
            {
                Log.Info("Tours: " + line);
            }
        }
    }
}
