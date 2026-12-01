using DistantWorlds.Types;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// The game writes ordinals in English in code (TextHelper.GetOrdinalNumberDescription: "4th"), for the names of new
/// fleets ("X Invasion Fleet" = "{0} Invasion Fleet"). The four texts that use it are feminine in Portuguese (Frota,
/// Força-Tarefa, Força de Defesa, Frota de Invasão), so the ordinal becomes "4ª": "4ª Frota de Invasão". Fleets
/// named before keep their name (the game saves it).
/// </summary>
internal static class Ordinals
{
    private static readonly HashSet<string> callers = new();

    public static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(TextHelper), nameof(TextHelper.GetOrdinalNumberDescription), new[] { typeof(int) }),
            postfix: new HarmonyMethod(typeof(Ordinals), nameof(Postfix)));
    }

    private static void Postfix(int number, ref string __result)
    {
        __result = number + "ª";
        // Who asks, once each: if a masculine text ever uses it, the log shows where.
        var caller = new System.Diagnostics.StackTrace(2, false).GetFrame(0)?.GetMethod();
        string name = caller == null ? "?" : caller.DeclaringType?.Name + "." + caller.Name;
        lock (callers)
        {
            if (callers.Add(name))
            {
                Log.Info($"Ordinal {number} -> {__result}, asked by {name}");
            }
        }
    }
}
