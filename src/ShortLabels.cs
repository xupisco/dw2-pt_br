using DistantWorlds.Types;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// Labels too wide for one box only. The ship's health box (the shield hexagon's tooltip: Escudos / Blindagem /
/// Casco, UserInterfaceHelper.DrawShipHealthSummary and DrawShipDamageReport) has room for about six capitals:
/// "BLINDAG" and "ESCUDO" came out cut (Leandro, 2026-11-30). The same keys are full width elsewhere (the research
/// tree's filters use "ComponentCategory Armor"), so they are shortened only while those two methods draw.
/// </summary>
internal static class ShortLabels
{
    private static readonly Dictionary<string, string> inHealthBox = new()
    {
        ["ComponentCategory Armor"] = "Blind.",
        ["Shields"] = "Escudo",
        // The components table under it: the headers ran into each other ("Não Construídas" over "Normal").
        // Confirmed in game 2026-11-30 (the watch log's stack showed only DrawPostScene, but they are asked inside).
        ["Amount"] = "Qtd.",
        ["Ship Count"] = "Qtd.",
        ["Unbuilt"] = "Não Constr.",
        ["Damaged"] = "Danif.",
        ["Destroyed"] = "Destr.",
        ["Disabled"] = "Desativ.",
    };

    [ThreadStatic] private static int depth;

    public static void Install(Harmony harmony)
    {
        foreach (var m in AccessTools.GetDeclaredMethods(typeof(UserInterfaceHelper))
            .Where(m => m.Name is nameof(UserInterfaceHelper.DrawShipHealthSummary) or nameof(UserInterfaceHelper.DrawShipDamageReport)))
        {
            harmony.Patch(m, prefix: new HarmonyMethod(typeof(ShortLabels), nameof(Enter)), finalizer: new HarmonyMethod(typeof(ShortLabels), nameof(Leave)));
        }
        // After our translation (Priority.High) and before other mods' postfixes.
        harmony.Patch(AccessTools.Method(typeof(TextResolver), nameof(TextResolver.GetText)),
            postfix: new HarmonyMethod(typeof(ShortLabels), nameof(Shorten)) { priority = Priority.HigherThanNormal });
    }

    private static void Enter() => depth++;

    private static Exception Leave(Exception __exception)
    {
        depth--;
        return __exception;
    }

    private static void Shorten(string tag, ref string __result)
    {
        if (depth > 0 && tag != null && inHealthBox.TryGetValue(tag, out string text))
        {
            __result = text;
        }
    }
}
