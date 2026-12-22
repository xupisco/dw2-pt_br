using System.Text.RegularExpressions;
using DistantWorlds.Types;
using DistantWorlds.UI;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// The new-game introduction ("Our faction is known as the X. Our government is Y...") is written in English inside
/// the game's code: its sentences are not GameText keys (the "Our faction is known as the X" keys exist but are not
/// what this dialog uses). Only the values inside (government, traits, skills, orb types) come translated. The
/// sentences are rewritten as the text reaches the dialog; what no rule knows stays in English and is logged.
/// </summary>
internal static class Intro
{
    private const string Marker = "Our faction is known as";
    private static readonly HashSet<string> logged = new();

    public static void Install(Harmony harmony)
    {
        var prefix = new HarmonyMethod(typeof(Intro), nameof(TextPrefix));
        int patched = 0;
        foreach (var m in AccessTools.GetDeclaredMethods(typeof(Dialog)).Where(m => m.Name == nameof(Dialog.SetText))
            .Concat(AccessTools.GetDeclaredMethods(typeof(ScrollablePanel)).Where(m => m.Name == nameof(ScrollablePanel.BindMarkupText))))
        {
            if (m.GetParameters().FirstOrDefault()?.Name == "text")
            {
                harmony.Patch(m, prefix: prefix);
                patched++;
            }
        }
        Log.Info($"Intro: {patched} text methods watched");
    }

    private static void TextPrefix(ref string text)
    {
        if (text == null || !text.Contains(Marker, StringComparison.Ordinal))
        {
            return;
        }
        string original = text;
        try
        {
            text = Translate(text);
        }
        catch (Exception e)
        {
            Log.Error("Intro: " + e.Message);
            return;
        }
        lock (logged)
        {
            if (logged.Add(original))
            {
                Log.Info($"Intro: [{Flat(original)}] -> [{Flat(text)}]");
            }
        }
    }

    // [^\n] keeps each rule inside its paragraph.
    private static readonly (Regex Pattern, Func<Match, string> Write)[] rules =
    {
        (R(@"Our faction is known as the ([^\n]+?)\.(?=\s|$)"), m => $"Nossa facção é conhecida como {m.Groups[1].Value}."),
        (R(@"Our government is ([^\n]+?)\.(?=\s|$)"), m => $"Nosso governo: {m.Groups[1].Value}."),
        (R(@"We are the ([^\n]+?), who are typically ([^\n]+?)\.(?=\s|$)"),
            m => $"Somos os {Race(m.Groups[1].Value)}, de temperamento geralmente {And(m.Groups[2].Value)}."),
        (R(@"We are the ([^\n]+?)\.(?=\s|$)"), m => $"Somos os {Race(m.Groups[1].Value)}."),
        (R(@"\b([A-Z][^\n.]*?) have natural skills in ([^\n]+?)\.(?=\s|$)"),
            m => $"{Capital(Plural(m.Groups[1].Value))} têm habilidades naturais em {And(m.Groups[2].Value)}."),
        (R(@"Our leader is ([^\n]+?), skilled in ([^\n]+?)\.(?=\s|$)"),
            m => $"Nosso líder é {m.Groups[1].Value}, habilidoso em {And(m.Groups[2].Value)}."),
        (R(@"Our leader is ([^\n]+?)\.(?=\s|$)"), m => $"Nosso líder é {m.Groups[1].Value}."),
        (R(@"Our home (colony|base) is ([^\n]+?), an? ([^\n]+?) in the ([^\n]+?) system\.(?=\s|$)"),
            m => $"{Home(m.Groups[1].Value)} é {m.Groups[2].Value}, {Orb(m.Groups[3].Value, definite: false)} no sistema {m.Groups[4].Value}."),
        (R(@"Our home (colony|base) is ([^\n]+?) in the ([^\n]+?) system\.(?=\s|$)"),
            m => $"{Home(m.Groups[1].Value)} é {m.Groups[2].Value}, no sistema {m.Groups[3].Value}."),
        (R(@"Our home (colony|base) is ([^\n]+?)\.(?=\s|$)"), m => $"{Home(m.Groups[1].Value)} é {m.Groups[2].Value}."),
        (R(@"Nearby is the ([^\n]+?)\.(?=\s|$)"), m => $"Aqui perto fica {Orb(m.Groups[1].Value, definite: true)}."),
        // A second body near the home colony, in the same paragraph.
        (R(@"Also nearby is the ([^\n]+?)\.(?=\s|$)"), m => $"Também por perto fica {Orb(m.Groups[1].Value, definite: true)}."),
        (R(@"Our faction has ([a-z]+) technology\.(?=\s|$)"), m => $"Nossa facção tem tecnologia {Tech(m.Groups[1].Value)}."),
        (R(@"We are just beginning to take our first steps into space\."), m => "Estamos apenas começando a dar nossos primeiros passos no espaço."),
        // The other technology levels are whole sentences of their own.
        (R(@"Our faction has basic space-faring technology and we are exploring our home system\."),
            m => "Nossa facção tem tecnologia espacial básica e estamos explorando nosso sistema natal."),
        (R(@"Our level of technology is expanding, allowing us to explore beyond our home system\."),
            m => "Nosso nível de tecnologia está crescendo, o que nos permite explorar além do nosso sistema natal."),
        (R(@"We have much advanced technology and continue to research further\."),
            m => "Temos muita tecnologia avançada e continuamos pesquisando."),
        (R(@"We have high levels of scientific knowledge, providing our faction with advanced technology\."),
            m => "Temos alto nível de conhecimento científico, o que dá à nossa facção tecnologia avançada."),
        // Written from the pieces in the game's code, not yet seen in the game.
        (R(@"We also have ([^\n]+?) amongst our population\.(?=\s|$)"), m => $"Também temos {Races(m.Groups[1].Value)} em nossa população."),
        (R(@"We also have another colony: ([^\n]+?)\.(?=\s|$)"), m => $"Também temos outra colônia: {m.Groups[1].Value}."),
        (R(@"We also have (\S+) other colonies: ([^\n]+?)\.(?=\s|$)"), m => $"Também temos outras {m.Groups[1].Value} colônias: {And(m.Groups[2].Value)}."),
        (R(@"We also have (\S+) other colonies\.(?=\s|$)"), m => $"Também temos outras {m.Groups[1].Value} colônias."),
        (R(@"Also nearby are ([^\n]+?)\.(?=\s|$)"), m => $"Também por perto ficam {Orbs(m.Groups[1].Value)}."),
        (R(@"Nearby are ([^\n]+?)\.(?=\s|$)"), m => $"Aqui perto ficam {Orbs(m.Groups[1].Value)}."),
        (R(@"We are at war with ([^\n]+?)\.(?=\s|$)"), m => $"Estamos em guerra com {Contacts(m.Groups[1].Value)}."),
        (R(@"We are in contact with ([^\n]+?)\.(?=\s*(\n|$))"), m => $"Estamos em contato com {Contacts(m.Groups[1].Value)}."),
        (R(@"Explore, Expand and Conquer!"), m => "Explore, Expanda e Conquiste!"),
    };

    private static Regex R(string pattern) => new(pattern, RegexOptions.CultureInvariant);

    internal static string Translate(string text)
    {
        foreach (var (pattern, write) in rules)
        {
            text = pattern.Replace(text, m => write(m));
        }
        return text;
    }

    private static string And(string list) => list.Replace(" and ", " e ");

    private static string Home(string kind) => kind == "base" ? "Nossa base natal" : "Nossa colônia natal";

    /// <summary>The game's plural of the one English race name ("Humans"); alien names stay as they are.</summary>
    private static string Plural(string race) => race == "Humans" ? "os Humanos" : "os " + race;

    private static string Race(string race) => race == "Humans" ? "Humanos" : race;

    private static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

    private static string Tech(string level) => level switch
    {
        "primitive" => "primitiva",
        "basic" => "básica",
        "limited" => "limitada",
        "moderate" => "moderada",
        "developed" => "desenvolvida",
        "advanced" => "avançada",
        _ => level,
    };

    private static string Contacts(string list)
    {
        list = list.Replace("an independent colony of ", "uma colônia independente de ");
        list = R(@"\(an? ([^()\n]+?) pirate faction\)").Replace(list, m => $"(uma facção pirata {Adjective(m.Groups[1].Value)})");
        list = R(@"\(an? ([^()\n]+?) faction\)").Replace(list, m => $"(uma facção {Adjective(m.Groups[1].Value)})");
        return And(list);
    }

    private static string Adjective(string race) => race is "Human" or "Humans" ? "humana" : race;

    private static string Races(string list) => And(R(@"\bHumans\b").Replace(list, m => "Humanos"));

    /// <summary>"the continental planeta X, the rochoso lua Y and the ..." -> each one with its article and agreement.</summary>
    private static string Orbs(string list) =>
        R(@"(^|, | and )the (.+?)(?=, the | and the |$)").Replace(list,
            m => (m.Groups[1].Value == " and " ? " e " : m.Groups[1].Value) + Orb(m.Groups[2].Value, definite: true));

    /// <summary>
    /// "continental planeta" (translated type, lowercase, then the noun) -> "um planeta continental";
    /// "rochoso silicoso lua Ehihoa" -> "a lua rochosa silicosa Ehihoa", with the agreement from OrbTypeDescription.json.
    /// </summary>
    internal static string Orb(string phrase, bool definite)
    {
        string planet = TextResolver.GetText("Planet")?.ToLowerInvariant();
        string moon = TextResolver.GetText("Moon")?.ToLowerInvariant();
        foreach (var (category, noun) in new[] { ("Planet", planet), ("Moon", moon) })
        {
            if (string.IsNullOrEmpty(noun))
            {
                continue;
            }
            int at = IndexOfWord(phrase, noun);
            if (at <= 0)
            {
                continue;
            }
            string type = phrase.Substring(0, at - 1);
            string rest = phrase.Substring(at + noun.Length);   // " Ehihoa" or ""
            string full = null;
            var orbType = Galaxy.OrbTypesStatic?.FirstOrDefault(t => t?.Name != null && string.Equals(t.Name, type, StringComparison.OrdinalIgnoreCase));
            if (orbType != null)
            {
                full = OrbNames.Lookup(category, orbType.OrbTypeId)?.ToLowerInvariant();
            }
            full ??= noun + " " + type;
            bool feminine = full.StartsWith(moon ?? "lua", StringComparison.Ordinal) || full.StartsWith("anã", StringComparison.Ordinal);
            string article = definite ? (feminine ? "a" : "o") : (feminine ? "uma" : "um");
            return $"{article} {full}{rest}";
        }
        return (definite ? "o " : "um ") + phrase;
    }

    private static int IndexOfWord(string s, string word)
    {
        int i = 0;
        while ((i = s.IndexOf(word, i, StringComparison.Ordinal)) >= 0)
        {
            bool start = i == 0 || s[i - 1] == ' ';
            bool end = i + word.Length == s.Length || s[i + word.Length] == ' ';
            if (start && end)
            {
                return i;
            }
            i += word.Length;
        }
        return -1;
    }

    private static string Flat(string s) => s.Replace("\r", "").Replace("\n", "\\n");
}
