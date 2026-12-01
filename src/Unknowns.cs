using DistantWorlds.Types;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// "Unknown" before a noun: the game builds it two ways, both with the adjective first and agreeing with nothing.
/// "Unknown X" ("Unknown {0}", our "{0} Desconhecido", {0} filled after the lookup) and, for an explorer's mission,
/// "Unknown" + " " + the orb's category in code ("Desconhecido Estrela"). Fixed where those texts end up: mission
/// descriptions ("Explorar sistema (Estrela Desconhecida)") and text as it is drawn.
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

    // Masculine nouns that also come after "Unknown" (the explorer's mission joins "Unknown" and the orb's category
    // in code: "Desconhecido Estrela").
    private static readonly string[] masculine = { "Planeta", "Asteroide", "Buraco Negro", "Cometa", "Sistema", "Objeto", "Local" };

    public static string Fix(string text)
    {
        if (text == null || !text.Contains("Desconhecid", StringComparison.Ordinal))
        {
            return text;
        }
        // "Desconhecido Estrela" (built in code): the noun first, the adjective agreeing with it.
        if (text.Contains("Desconhecido ", StringComparison.Ordinal))
        {
            foreach (string noun in feminine)
            {
                text = text.Replace("Desconhecido " + noun, noun + Feminine, StringComparison.Ordinal);
            }
            foreach (string noun in masculine)
            {
                text = text.Replace("Desconhecido " + noun, noun + Masculine, StringComparison.Ordinal);
            }
        }
        // "{0} Desconhecido" (the "Unknown X" text): the adjective agreeing with the noun.
        if (text.Contains(Masculine, StringComparison.Ordinal))
        {
            foreach (string noun in feminine)
            {
                text = text.Replace(noun + Masculine, noun + Feminine, StringComparison.Ordinal);
            }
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
