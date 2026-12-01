using DistantWorlds.Types;
using DistantWorlds.UI;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// The tours the player has seen are kept by name (UserInterfaceController.TourItemsSeen). With the translation on,
/// the "a tour is available" hint for the Diplomacy screen kept coming back after the tour was taken to its end and
/// even after "Disable all tours" (2026-11-30). The log showed why: the screens ask by their name as shown
/// (TourItem.ResolveTourTitle -> "Diplomacia", CheckShowTour("Diplomacia")), while the list holds names of either
/// language ("Your Empire", "Seu Império", "Colonies"...). So every tour's name in the list is kept in both
/// languages (whichever is compared, it is found); the calls are logged once each. Confirmed in game: the hint left.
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
            // Only the tours' own names (and their Portuguese): the game keeps nothing else in this list.
            var titles = new HashSet<string>((UserInterfaceController.TourItems ?? new TourItemList()).Where(t => t?.Title != null).Select(t => t.Title));
            // Text keys that are no tour, put there by the first version of this fix ("MessageType Colonies" next to
            // "Colônias"), go away.
            int removed = seen.RemoveAll(e => !titles.Contains(e) && Text.Pt(e) is { } p && p != e && seen.Contains(p));
            var add = new List<string>();
            foreach (string name in seen.ToList())
            {
                if (titles.Contains(name))
                {
                    if (Text.Pt(name) is { } pt && !seen.Contains(pt))
                    {
                        add.Add(pt);
                    }
                    continue;
                }
                foreach (string key in Text.KeysOf(name).Where(titles.Contains))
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
            Once($"seen [{string.Join(", ", seen)}]" + (add.Count > 0 ? $" (added {string.Join(", ", add.Distinct())})" : "") + (removed > 0 ? $" (removed {removed})" : ""));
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
