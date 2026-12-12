namespace DW2PtBr;

/// <summary>
/// English texts the game keeps in the save and draws as they are, with no text key: the diplomacy factors a race's
/// language research leaves in each relation (ResearchProjectDefinition.DiplomacyFactors, copied by
/// Empire.AddDiplomacyIncidents), and the reputation penalty for declaring war on the Haakonish
/// (Race.WarDeclaredAgainstUsReputationImpactDescription, kept in Empire.Reputation), and the factors events leave
/// (GameEvent actions AddEmpireIncidentFactorGeneral and ChangeEmpireReputation: "You dismissed our ancient legends
/// of unity."), already in the save when the event fired in English. Translating the research definitions would reach only new research and would write
/// Portuguese into the save, so the whole text is swapped as it is drawn (text\Drawn.pt-BR.txt, English;Portuguese).
/// Also a few texts the game puts together from two keys that read wrong joined: "Fugir de" + "aqui" (the escape
/// mission with no target) is drawn "Fugir daqui"; "here" alone stays "aqui".
/// </summary>
internal static class DrawnTexts
{
    private static Dictionary<string, string> table = new();

    public static void Load(string path)
    {
        table = File.Exists(path) ? Text.Parse(path) : new Dictionary<string, string>();
        Log.Info($"Drawn texts: {table.Count}");
    }

    public static string Fix(string text) =>
        text != null && table.Count > 0 && table.TryGetValue(text, out string pt) ? pt : text;
}
