namespace DW2PtBr;

/// <summary>
/// The words of Refreshed Galaxy and Overlays' windows (Map display, Choose symbols) and map labels, for ModTexts. They
/// are translated as the window gets them, not where they are written: the mod also saves and compares some of them
/// ("Tactical", "Off"). A text a new version adds passes through in English.
/// </summary>
internal static class GalaxyTexts
{
    // The choices of a row, by its English label. The same word has another gender, or meaning, in another row.
    private static readonly Dictionary<string, Dictionary<string, string>> choices = new()
    {
        ["Labels"] = new() { ["Calm"] = "Discretas", ["Full"] = "Completas" },
        ["Fuel marks"] = new() { ["On"] = "Ligadas", ["Off"] = "Desligadas" },
        ["Territory"] = new() { ["Full"] = "Completo", ["Borders only"] = "Só fronteiras", ["Off"] = "Desligado" },
        ["Ships close in"] = new() { ["Normal"] = "Normal", ["Tactical"] = "Tática", ["Clean"] = "Limpa" },
        ["Ship symbols"] = new()
        {
            ["Everything"] = "Tudo", ["Private faded"] = "Privadas apagadas", ["Private hidden"] = "Privadas ocultas",
            ["Military focus"] = "Foco militar", ["Custom"] = "Personalizado",
        },
        // Choose symbols: each symbol, and the sets.
        ["(level)"] = new() { ["Full"] = "Normal", ["Faded"] = "Apagado", ["Hidden"] = "Oculto" },
        ["(set)"] = new()
        {
            ["Everything"] = "Tudo", ["Private sector faded"] = "Setor privado apagado",
            ["Private sector hidden"] = "Setor privado oculto", ["Military focus"] = "Foco militar",
        },
    };

    private static readonly Dictionary<string, string> words = new()
    {
        // Map display.
        ["MAP DISPLAY"] = "EXIBIÇÃO DO MAPA",
        ["Labels"] = "Etiquetas",
        ["Fuel marks"] = "Combustível",
        ["Territory"] = "Território",
        ["Ships close in"] = "Naves de perto",
        ["Ship symbols"] = "Símbolos",
        ["Choose symbols..."] = "Escolher símbolos...",
        ["Reset to default"] = "Restaurar padrão",
        ["Quiet names and marks; details when you hover or zoom in"] = "Nomes e marcas discretos; detalhes ao passar o mouse ou aproximar",
        ["A panel with details on every settled system"] = "Um painel com detalhes em cada sistema colonizado",
        ["Only names now: the game's Location Badges button is on Basic"] = "Só nomes agora: o botão Indicadores de Localização do jogo está em Básico",
        ["No names now: the game's Location Badges button is Off"] = "Sem nomes agora: o botão Indicadores de Localização do jogo está desligado",
        ["Only a warning where a colony of yours runs low"] = "Só um aviso onde uma colônia sua está com pouco",
        ["A drop beside each system where you have fuel"] = "Uma gota ao lado de cada sistema onde você tem combustível",
        ["Calm labels only; Full labels show fuel on their panels"] = "Só nas etiquetas discretas; as completas mostram no painel",
        ["Borders, emblems and names, no fill"] = "Fronteiras, emblemas e nomes, sem preenchimento",
        ["No territory on the galaxy map"] = "Sem território no mapa da galáxia",
        ["Fill, borders, emblems and names"] = "Preenchimento, fronteiras, emblemas e nomes",
        ["Frames on every ship (Shift + , turns this on and off)"] = "Moldura em todas as naves (Shift + , liga e desliga)",
        ["No symbols, frames or panels, for watching battles"] = "Sem símbolos, molduras ou painéis, para assistir às batalhas",
        ["Frames on the ship you hover or select"] = "Moldura na nave selecionada ou sob o mouse",
        ["Every ship and station symbol in full"] = "Todos os símbolos de naves e estações normais",
        ["Freighters, passenger and mining ships faded"] = "Cargueiros e naves de passageiros e de mineração apagados",
        ["Freighters, passenger and mining ships hidden"] = "Cargueiros e naves de passageiros e de mineração ocultos",
        ["Warships, spaceports and defensive bases stand out"] = "Destaque para belonaves, portos espaciais e bases defensivas",
        ["Your own choices, set in Choose symbols"] = "Suas escolhas, feitas em Escolher símbolos",
        // Choose symbols.
        ["SHIP AND STATION SYMBOLS"] = "SÍMBOLOS DE NAVES E ESTAÇÕES",
        ["SETS"] = "GRUPO",
        ["Faded: about a fifth as strong. Hovered and selected ships always show; hidden ones can still be clicked."] =
            "Apagado: cerca de um quinto da força. Naves selecionadas ou sob o mouse sempre aparecem; as ocultas ainda são clicáveis.",
        ["WARSHIPS"] = "BELONAVES",
        ["STATIONS"] = "ESTAÇÕES",
        ["CIVILIAN SHIPS"] = "NAVES CIVIS",
        ["OTHER"] = "OUTROS",
        ["Escort"] = "Escolta",
        ["Frigate"] = "Fragata",
        ["Destroyer"] = "Destroyer",
        ["Cruiser"] = "Cruzador",
        ["Capital ship"] = "Encouraçado",
        ["Carrier"] = "Porta-Naves",
        ["Troop transport"] = "Transporte de tropas",
        ["Planet destroyer"] = "Destruidor de planetas",
        ["Fleets"] = "Frotas",
        ["Small spaceport"] = "Porto espacial (P)",
        ["Medium spaceport"] = "Porto espacial (M)",
        ["Large spaceport"] = "Porto espacial (G)",
        ["Defensive base"] = "Base defensiva",
        ["Research station"] = "Estação de pesquisa",
        ["Monitoring station"] = "Estação de monitoramento",
        ["Mining station"] = "Estação de mineração",
        ["Resort station"] = "Base de lazer",
        ["Small freighter"] = "Cargueiro (P)",
        ["Medium freighter"] = "Cargueiro (M)",
        ["Large freighter"] = "Cargueiro (G)",
        ["Passenger ship"] = "Nave de passageiros",
        ["Mining ship"] = "Nave de mineração",
        ["Fuel tanker"] = "Nave-tanque",
        ["Explorer"] = "Nave de exploração",
        ["Construction ship"] = "Nave de construção",
        ["Colony ship"] = "Nave colonial",
        ["Abandoned ships"] = "Naves abandonadas",
        // Planet panel, with Freighter Logistics or Troop Logistics.
        ["Troop HQ"] = "QG de tropas",
        ["Construction hub"] = "Centro de construção",
        ["Staging zone"] = "Zona de reunião",
        // Nebula labels: "<name> · <kind>".
        ["Nebula"] = "Nebulosa",
        ["Galactic storm"] = "Tempestade Galáctica",
        ["Ion storm"] = "Tempestade de Íons",
        ["Radiation zone"] = "Zona de Radiação",
        ["Gravitic storm"] = "Tempestade Gravitacional",
        ["not explored"] = "inexplorada",
    };

    internal static IEnumerable<string> English => words.Keys.Concat(choices.Values.SelectMany(c => c.Keys));

    public static string Word(string text) => text != null && words.TryGetValue(text, out var pt) ? pt : text;

    /// <summary>The buttons of one choice; the row is told by the words themselves.</summary>
    public static string[] Choices(string[] labels)
    {
        var row = labels == null ? null : choices.Values.FirstOrDefault(c => labels.All(c.ContainsKey));
        return row == null ? labels : labels.Select(l => row[l]).ToArray();
    }

    /// <summary>The Map display button's tooltip: a line "Labels: Calm" for each row.</summary>
    public static string Summary(string text) => text == null ? null : string.Join("\n", text.Split('\n').Select(line =>
    {
        int at = line.IndexOf(": ", StringComparison.Ordinal);
        if (at < 0)
        {
            return line;
        }
        string label = line[..at], value = line[(at + 2)..];
        return $"{Word(label)}: {(choices.TryGetValue(label, out var row) && row.TryGetValue(value, out var pt) ? pt : value)}";
    }));

    public static string Nebula(string text)
    {
        int at = text?.LastIndexOf(" · ", StringComparison.Ordinal) ?? -1;
        return at < 0 ? Word(text) : $"{Word(text[..at])} · {Word(text[(at + 3)..])}";
    }
}
