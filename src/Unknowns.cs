using DistantWorlds.Types;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// "Unknown X" ("Unknown {0}") gets the noun first in Portuguese ("{0} Desconhecido"), and the game fills {0} after
/// the text is looked up, so the adjective cannot agree there: "Estrela Desconhecido". Fixed where those texts end
/// up: mission descriptions (an explorer's "Explorar sistema (Estrela Desconhecida)") and text as it is drawn.
/// </summary>
internal static class Unknowns
{
    private const string Masculine = " Desconhecido";
    private const string Feminine = " Desconhecida";

    // The nouns that can come in {0}, feminine in Portuguese (orb categories and the like).
    private static readonly string[] feminine =
    {
        "Estrela", "Lua", "Nebulosa", "Nuvem", "Anomalia", "Ruína", "Ruínas", "Estação", "Base", "Nave", "Frota",
        "Criatura", "Colônia", "Raça", "Facção", "Localização", "Forma de Vida",
    };

    public static string Fix(string text)
    {
        if (text == null || !text.Contains(Masculine, StringComparison.Ordinal))
        {
            return text;
        }
        foreach (string noun in feminine)
        {
            text = text.Replace(noun + Masculine, noun + Feminine, StringComparison.Ordinal);
        }
        return text;
    }

    public static void Install(Harmony harmony)
    {
        int patched = 0;
        foreach (var m in AccessTools.GetDeclaredMethods(typeof(TextHelper)))
        {
            if (m.IsStatic && m.ReturnType == typeof(string) && m.Name.StartsWith("ResolveMissionDescription", StringComparison.Ordinal))
            {
                harmony.Patch(m, postfix: new HarmonyMethod(typeof(Unknowns), nameof(Postfix)));
                patched++;
            }
        }
        Log.Info($"Unknown X: {patched} mission description methods watched");
    }

    private static void Postfix(ref string __result) => __result = Fix(__result);
}
