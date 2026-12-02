using System.Text.RegularExpressions;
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

    /// <summary>
    /// Tables with fixed columns, by the text as drawn (several are built before the drawing, so the key is not asked
    /// inside it): a component's stats (DrawComponentStats: the research tooltip, about 217 px of label) and a design's
    /// summary (DrawShipSummary: the design screen's right panel, 180 px of label, 37-47 px energy headers). Seen
    /// with the text picker, 2026-12-02. Elsewhere these keys keep their full text ("Escudos", "Produção").
    /// </summary>
    private static readonly Dictionary<string, string> inTables = new()
    {
        ["Consumo de Energia em Cruzeiro"] = "Energia em Cruzeiro",
        ["Consumo de Energia para Vetoração"] = "Energia de Vetoração",
        ["Taxa de Conversão de Combustível em Energia"] = "Conversão Combust./Energia",
        ["Capacidade de Armazenamento do Reator"] = "Armazenamento do Reator",
        ["Isolamento de Bloqueio de Hiperespaço"] = "Isolamento Antibloqueio",
        ["Excedente de Saída de Energia"] = "Excedente de Energia",
        ["Tempo de Iniciação de Salto"] = "Tempo de Início do Salto",
        ["Produção"] = "Prod.",
        ["Estático"] = "Estát.",
        ["Motores"] = "Motor",
        ["Escudos"] = "Escudo",
        ["Energia Máxima"] = "Energia Máx.",
        ["DPS Sustentado"] = "DPS Contínuo",
        ["Defesa de Ponto"] = "Def. de Ponto",
        ["Casco + Blindagem"] = "Casco+Blind.",
        ["COMBUST."] = "COMB.",
    };

    /// <summary>Texts built with numbers: "Queima-Roupa 6.0, Alcance Máximo 2.8", "Reatores geram 428.6 energia...".</summary>
    private static readonly (Regex Pattern, string Replacement)[] inTablesBuilt =
    {
        (new Regex(@"^Queima-Roupa (.+), Alcance Máximo (.+)$"), "Queima-Roupa $1, Alc. Máx. $2"),
        (new Regex(@"^Reatores geram (.+) energia por unidade de combustível$"), "Reatores: $1 de energia por unidade de combustível"),
    };

    [ThreadStatic] private static int tableDepth;
    private static readonly HashSet<string> tableLogged = new();

    public static void Install(Harmony harmony)
    {
        foreach (var m in AccessTools.GetDeclaredMethods(typeof(UserInterfaceHelper))
            .Where(m => m.Name is nameof(UserInterfaceHelper.DrawComponentStats) or nameof(UserInterfaceHelper.DrawShipSummary)))
        {
            // First, so the depth is up before any other mod's prefix draws the table itself (Settings Keeper skips
            // DrawShipSummary and draws its own grid): with the same priority the order would be the load order.
            harmony.Patch(m, prefix: new HarmonyMethod(typeof(ShortLabels), nameof(EnterTable)) { priority = Priority.First },
                finalizer: new HarmonyMethod(typeof(ShortLabels), nameof(LeaveTable)));
        }
        foreach (var m in AccessTools.GetDeclaredMethods(typeof(DrawingHelper))
            .Where(m => m.IsStatic && m.GetParameters().Any(p => p.Name == "text" && p.ParameterType == typeof(string))))
        {
            harmony.Patch(m, prefix: new HarmonyMethod(typeof(ShortLabels), nameof(InTable)));
        }
        foreach (var m in AccessTools.GetDeclaredMethods(typeof(UserInterfaceHelper))
            .Where(m => m.Name is nameof(UserInterfaceHelper.DrawShipHealthSummary) or nameof(UserInterfaceHelper.DrawShipDamageReport)))
        {
            harmony.Patch(m, prefix: new HarmonyMethod(typeof(ShortLabels), nameof(Enter)), finalizer: new HarmonyMethod(typeof(ShortLabels), nameof(Leave)));
        }
        // After our translation (Priority.High) and before other mods' postfixes.
        harmony.Patch(AccessTools.Method(typeof(TextResolver), nameof(TextResolver.GetText)),
            postfix: new HarmonyMethod(typeof(ShortLabels), nameof(Shorten)) { priority = Priority.HigherThanNormal });
    }

    // __state: whether our prefix ran. A finalizer runs even when an earlier prefix returned false and skipped ours,
    // and without it the depth would go below zero and the short labels would stop for the rest of the session.
    private static void EnterTable(out bool __state)
    {
        tableDepth++;
        __state = true;
    }

    private static Exception LeaveTable(Exception __exception, bool __state)
    {
        if (__state)
        {
            tableDepth--;
        }
        return __exception;
    }

    private static void InTable(ref string text)
    {
        if (tableDepth <= 0 || string.IsNullOrEmpty(text))
        {
            return;
        }
        string original = text;
        if (inTables.TryGetValue(text, out string shorter))
        {
            text = shorter;
        }
        else
        {
            foreach (var (pattern, replacement) in inTablesBuilt)
            {
                if (pattern.IsMatch(text))
                {
                    text = pattern.Replace(text, replacement);
                    break;
                }
            }
        }
        if (!ReferenceEquals(text, original))
        {
            lock (tableLogged)
            {
                if (tableLogged.Count < 40 && tableLogged.Add(original))
                {
                    Log.Info($"Short label in a table: [{original}] -> [{text}]");
                }
            }
        }
    }

    // __state as in EnterTable.
    private static void Enter(out bool __state)
    {
        depth++;
        __state = true;
    }

    private static Exception Leave(Exception __exception, bool __state)
    {
        if (__state)
        {
            depth--;
        }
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
