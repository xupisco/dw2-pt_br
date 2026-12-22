using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// Texts other mods write in English in their code, with no translation of their own (Settings Keeper and Music Box
/// have one: translations\pt-BR). The string literals of the listed methods are swapped as the method is patched, so
/// the numbers and names the mod puts between them stay, and it measures the Portuguese text. A literal or method a
/// new version no longer has is logged and stays in English. Nothing happens without the mod.
///
/// Refreshed Galaxy and Overlays (DW2R-Galaxy-View, Workshop 3840104109, read from 1.0.27 on 2026-12-22): the builds
/// that do not fit a panel's row ("+42 more", with the list as its tooltip), a station's queue, the map's labels and the
/// Map display and Choose symbols windows (their words are in GalaxyTexts).
///
/// Refreshed Comms (DW2R-Comms, Workshop 3860066890, read from 0.6.2 on 2026-12-22): its window and tooltips. The
/// ship kinds in a tooltip are made elsewhere and the mod also uses them to choose lines, so they are translated as
/// the tooltip reads them (Read). What the ships say is CommsLines, not this.
/// </summary>
internal static class ModTexts
{
    /// <param name="Texts">English literal -> Portuguese; "literal#2" is only its second place in the method.</param>
    /// <param name="Read">A field or method of the mod that gives a string -> what the string goes through right after.</param>
    /// <param name="Args">A parameter of the method -> what it goes through before the method starts.</param>
    private sealed record Entry(string Type, string Method, Dictionary<string, string> Texts,
        Dictionary<string, Func<string, string>> Read = null, Dictionary<string, Delegate> Args = null);

    private const string GalaxyView = "DW2R-Galaxy-View";
    private const string Comms = "DW2R-Comms";
    private const string CommsHud = "DW2R_Comms.UI.CommsHud";
    private const string CommsPanel = "DW2R_Comms.UI.CommsPanel";
    private const string GalaxyStars = "DW2R_Galaxy_View.Stars.";
    private const string BuildScreen = GalaxyStars + "BuildScreenSymbolsFeature";

    private static readonly Dictionary<string, Entry[]> mods = new()
    {
        [GalaxyView] = new Entry[]
        {
            new(BuildScreen, "MoreText", new() { [" more"] = "" }),
            new(BuildScreen, "HiddenTip", new()
            {
                ["[B]"] = "[B]Mais ",
                [" more build[/B]"] = " construção[/B]",
                [" more builds[/B]"] = " construções[/B]",
                ["\n... and "] = "\n... e mais ",
                [" more designs"] = " projetos",
            }),
            new(BuildScreen + "+SelectionPanel_DrawItemLists", "Postfix", new()
            {
                ["Click to open the construction yards"] = "Clique para abrir os estaleiros",
            }),
            new(GalaxyStars + "SystemBadgesFeature", "AddBuildLines", new()
            {
                [" more in the queue"] = " na fila",
            }),
            new(GalaxyStars + "SystemBadgesFeature", "FuelRowDetail", new()
            {
                ["· Colonies "] = "· Colônias ",
                [" · Stations "] = " · Estações ",
            }),
            new(GalaxyStars + "SystemBadgesFeature", "RefreshFuel", new() { ["fuel"] = "combustível" }),
            new(GalaxyStars + "SystemBadgesFeature", "TimeLeft", new()
            {
                [" years left"] = " anos restantes",
                [" months left"] = " meses restantes",
            }),
            new(GalaxyStars + "SystemBadgesFeature", "DrawOrbHover", new(), new() { ["Item3"] = GalaxyTexts.Word }),
            new(GalaxyStars + "RangeRingsFeature+DrawShipFuelRange", "Postfix", new() { ["Fuel "] = "Combustível " }),
            new(GalaxyStars + "RangeRingsFeature+DrawFleetFuelRange", "Postfix", new()
            {
                ["Fuel "] = "Combustível ",
                ["% (lowest)"] = "% (menor)",
            }),
            new(GalaxyStars + "RangeRingsFeature", "Draw", new() { ["Jump"] = "Salto" }),
            new(GalaxyStars + "ColonyRangeFeature", "DrawAll", new() { ["Colony range "] = "Alcance de colonização " }),
            new(GalaxyStars + "NebulaBoundariesFeature", "Label", new(), Args: new() { ["text"] = GalaxyTexts.Nebula }),
            new(GalaxyStars + "TacticalOverlayFeature", "DrawNote", new()
            {
                ["Tactical overlay on  (Shift + ,)"] = "Visão tática ligada  (Shift + ,)",
                ["Tactical overlay off  (Shift + ,)"] = "Visão tática desligada  (Shift + ,)",
            }),
            new(GalaxyStars + "OverlayButtonsFeature", "Tick", new()
            {
                ["Map display\n\n"] = "Exibição do mapa\n\n",
                ["\n\nClick to change what the map shows."] = "\n\nClique para mudar o que o mapa mostra.",
            }, new() { ["Summary"] = GalaxyTexts.Summary }),
            new(GalaxyStars + "MapWindow", "Button", new(), Args: new() { ["text"] = GalaxyTexts.Word }),
            new(GalaxyStars + "MapWindow", "Refresh", new(), new() { ["Invoke"] = GalaxyTexts.Word }),
            new(GalaxyStars + "SymbolWindow", "Label", new(), Args: new() { ["text"] = GalaxyTexts.Word }),
            new(GalaxyStars + "SymbolWindow", "Choice", new(), Args: new() { ["labels"] = GalaxyTexts.Choices }),
            new(GalaxyStars + "SymbolWindow", "Build", new() { ["Reset to default"] = "Restaurar padrão" }),
            new(GalaxyStars + "SymbolWindow", "Refresh", new() { ["Custom"] = "Personalizado" }),
        },
        [Comms] = new Entry[]
        {
            new(CommsHud, "Draw", new()
            {
                ["Fighting in "] = "Combate em ",
                [": "] = " (novas: ",
                [" new"] = ")",
                [". Click to listen."] = ". Clique para ouvir.",
                ["No traffic on this channel yet."] = "Nada neste canal ainda.",
                ["Zoom in to a system to hear its local comms."] = "Aproxime-se de um sistema para ouvir as conversas.",
                ["Quiet here."] = "Tudo quieto por aqui.",
                ["Zoom in close to hear your ships here."] = "Aproxime-se mais para ouvir suas naves.",
                ["Idle chatter is off. Battles show here when you look at one."] = "Conversas de rotina desligadas. Aqui só aparecem combates.",
            }, new() { ["Number"] = CommsFill.CountWord }),
            new(CommsHud, "DrawModeSwitch", new()
            {
                ["On screen and in the chat box"] = "Na tela e na janela",
                ["Chat box only"] = "Só na janela",
                ["Click to keep messages in the chat box only."] = "Clique para deixar as mensagens só na janela.",
                ["Click to also show each under the ship saying it."] = "Clique para mostrar também embaixo da nave que fala.",
            }),
            new(CommsHud, "DrawTip", new()
            {
                ["Shields"] = "Escudos",
                ["Shields#2"] = "Blindagem",   // Only measured, for the column's width: the longest of the three.
                ["Armor"] = "Blindagem",
                ["Hull"] = "Casco",
                [", Admiral "] = ", almirante ",
                [" commander"] = "",           // In CommsFill.Commander.
                [", hailing us"] = ", nos chamando",
                ["Average of its ships"] = "Média das naves da frota",
                ["Click to view the colony"] = "Clique para ver a colônia",
                ["Click to view the fleet"] = "Clique para ver a frota",
                ["Click to view the ship"] = "Clique para ver a nave",
            }, new() { ["TypeLabel"] = CommsFill.Label, ["Persona"] = CommsFill.Commander }),
            new(CommsPanel, "Tabs", new() { [" (over)"] = " (fim)" }),
            new(CommsPanel, "Tick", new() { ["Show or hide your ships' chatter."] = "Mostra ou esconde as conversas das suas naves." }),
        },
    };

    private static readonly Dictionary<MethodBase, Entry> swaps = new();
    private static readonly HashSet<string> done = new();
    private static volatile bool look;

    public static void Install()
    {
        AppDomain.CurrentDomain.AssemblyLoad += (_, e) =>
        {
            if (mods.ContainsKey(e.LoadedAssembly.GetName().Name ?? ""))
            {
                look = true;
            }
        };
        look = true;
    }

    /// <summary>On the game's thread, every update; only does something after one of the mods was loaded.</summary>
    public static void Check()
    {
        if (!look)
        {
            return;
        }
        look = false;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            string name = assembly.GetName().Name ?? "";
            if (mods.TryGetValue(name, out var entries) && done.Add(name))
            {
                Apply(assembly, name, entries);
            }
        }
    }

    private static void Apply(Assembly assembly, string name, Entry[] entries)
    {
        var harmony = new Harmony("dw2ptbr.modtexts");
        int count = 0;
        foreach (var entry in entries)
        {
            try
            {
                var type = assembly.GetType(entry.Type) ?? throw new TypeLoadException(entry.Type);
                var method = AccessTools.DeclaredMethod(type, entry.Method) ?? throw new MissingMethodException(entry.Type, entry.Method);
                swaps[method] = entry;
                // Last: another mod may find its place in the method by the English text (UI Themes does, in Comms' DrawTip).
                harmony.Patch(method, transpiler: new HarmonyMethod(typeof(ModTexts), nameof(Swap)) { priority = Priority.Last });
                count++;
            }
            catch (Exception e)
            {
                Log.Warn($"{name}: {entry.Method} stays in English: {e.Message}");
            }
        }
        Log.Info($"Texts of {name} {assembly.GetName().Version}: {count} of {entries.Length} methods translated.");
    }

    private static IEnumerable<CodeInstruction> Swap(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var (_, _, texts, read, args) = swaps[original];
        var missing = new HashSet<string>(texts.Keys);
        var reads = new HashSet<string>(read?.Keys ?? Enumerable.Empty<string>());
        var places = new Dictionary<string, int>();
        foreach (var (name, change) in args ?? new())
        {
            var parameter = original.GetParameters().FirstOrDefault(p => p.Name == name && p.ParameterType == change.Method.ReturnType);
            if (parameter == null)
            {
                missing.Add(name);
                continue;
            }
            int at = parameter.Position + (original.IsStatic ? 0 : 1);
            yield return new CodeInstruction(OpCodes.Ldarg, (short)at);
            yield return new CodeInstruction(OpCodes.Call, change.Method);
            yield return new CodeInstruction(OpCodes.Starg, (short)at);
        }
        foreach (var c in instructions)
        {
            if (c.opcode == OpCodes.Ldstr && c.operand is string english && texts.TryGetValue(english, out var pt))
            {
                places[english] = places.GetValueOrDefault(english) + 1;
                string place = $"{english}#{places[english]}";
                c.operand = texts.TryGetValue(place, out var here) ? here : pt;
                missing.Remove(english);
                missing.Remove(place);
            }
            yield return c;
            if (read != null && c.operand is MemberInfo member && read.TryGetValue(member.Name, out var change)
                && (c.opcode == OpCodes.Ldfld && ((FieldInfo)member).FieldType == typeof(string) || c.operand is MethodInfo { ReturnType: var type } && type == typeof(string)))
            {
                reads.Remove(member.Name);
                yield return new CodeInstruction(OpCodes.Call, change.Method);
            }
        }
        missing.UnionWith(reads);
        foreach (var english in missing)
        {
            Log.Warn($"{original.DeclaringType?.Name}.{original.Name}: \"{english.Trim()}\" not found.");
        }
    }
}
