using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DW2PtBr;

/// <summary>
/// Fills the placeholders of a Portuguese Refreshed Comms line. The mod's own LineBank.Fill writes English: numbers as
/// words, "an" before a vowel, "one ship", and the values themselves (ship kinds, "Human raider", "red giant", "nine
/// planets"). Here the values are translated and the words around them agree: the article before a ship kind or a
/// star ("o {target}" -> "a fragata"), "{enemy}" after its noun ("naves humanas"), "{count}" with the noun after it
/// ("duas naves", "uma nave"). The rules a line must follow are in comms\GUIA.md. No game types here, so it can be
/// tested alone.
/// </summary>
internal static class CommsFill
{
    /// <summary>"continental planet" or "rochoso metálico moon" -> "um planeta continental"; set by CommsLines.</summary>
    public static Func<string, string> Orb;

    /// <summary>The mod's ship kinds (Detector.TypeLabel, lowercase) -> Portuguese and whether it is feminine.</summary>
    private static readonly Dictionary<string, (string Text, bool Feminine)> kinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["escort"] = ("escolta", true),
        ["frigate"] = ("fragata", true),
        ["destroyer"] = ("destroyer", false),
        ["cruiser"] = ("cruzador", false),
        ["capital ship"] = ("encouraçado", false),
        ["carrier"] = ("porta-naves", false),
        ["troop transport"] = ("transporte de tropas", false),
        ["small freighter"] = ("cargueiro pequeno", false),
        ["medium freighter"] = ("cargueiro médio", false),
        ["large freighter"] = ("cargueiro grande", false),
        ["mining ship"] = ("nave mineradora", true),
        ["construction ship"] = ("nave de construção", true),
        ["exploration ship"] = ("nave de exploração", true),
        ["passenger liner"] = ("nave de passageiros", true),
        ["colony ship"] = ("nave colonial", true),
        ["small spaceport"] = ("porto espacial pequeno", false),
        ["medium spaceport"] = ("porto espacial médio", false),
        ["large spaceport"] = ("porto espacial grande", false),
        ["mining station"] = ("estação de mineração", true),
        ["defensive base"] = ("base defensiva", true),
        ["research station"] = ("estação de pesquisa", true),
        ["monitoring station"] = ("estação de monitoramento", true),
        ["resort"] = ("base de lazer", true),
        ["resort base"] = ("base de lazer", true),
        ["fighter interceptor"] = ("interceptador", false),
        ["fighter bomber"] = ("bombardeiro", false),
        ["fuel tanker"] = ("nave-tanque", true),
        ["planet destroyer"] = ("destruidor de planetas", false),
    };

    /// <summary>Kinds as the game writes them in Portuguese (an abandoned ship's message), for their gender.</summary>
    private static readonly Dictionary<string, bool> feminineByText = BuildGenders();

    private static Dictionary<string, bool> BuildGenders()
    {
        var d = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var (text, feminine) in kinds.Values)
        {
            d[text] = feminine;
        }
        return d;
    }

    private static readonly Dictionary<string, (string Ms, string Fs, string Mp, string Fp)> pirates = new(StringComparer.Ordinal)
    {
        ["raider"] = ("incursor", "incursora", "incursores", "incursoras"),
        ["smuggler"] = ("contrabandista", "contrabandista", "contrabandistas", "contrabandistas"),
        ["mercenary"] = ("mercenário", "mercenária", "mercenários", "mercenárias"),
        ["pirate"] = ("pirata", "pirata", "piratas", "piratas"),
    };

    private static readonly Dictionary<string, string> piratePlurals = new(StringComparer.Ordinal)
    {
        ["raiders"] = "raider", ["smugglers"] = "smuggler", ["mercenaries"] = "mercenary", ["pirates"] = "pirate",
    };

    /// <summary>English race plurals the mod writes; race names stay as the game has them, except Human.</summary>
    private static readonly HashSet<string> racePlurals = new(StringComparer.Ordinal)
    {
        "Ackdarians", "Teekans", "Gizureans", "Kiadians", "Naxxilians", "Securans", "Atuuks", "Dhayuts", "Quamenos",
    };

    /// <summary>Stars whose lowercase name is not said as it is ("sequência principal").</summary>
    private static readonly Dictionary<string, string> stars = new(StringComparer.OrdinalIgnoreCase)
    {
        ["main sequence star"] = "estrela da sequência principal",
        ["sequência principal"] = "estrela da sequência principal",
        ["supergiant"] = "supergigante",
        ["neutron star"] = "estrela de nêutrons",
        ["red giant"] = "gigante vermelha",
        ["blue giant"] = "gigante azul",
        ["white dwarf"] = "anã branca",
        ["red dwarf"] = "anã vermelha",
        ["brown dwarf"] = "anã marrom",
        ["black hole"] = "buraco negro",
    };

    // Masculine -> feminine, for the word right before a value whose gender is known.
    private static readonly string[] articles =
    {
        "o a", "do da", "no na", "ao à", "pelo pela", "um uma", "num numa", "dum duma", "este esta", "esse essa", "aquele aquela",
        "deste desta", "desse dessa", "daquele daquela", "neste nesta", "nesse nessa", "naquele naquela", "outro outra", "nosso nossa",
        "nenhum nenhuma", "algum alguma", "último última", "primeiro primeira", "próximo próxima", "mesmo mesma",
    };

    private static readonly Dictionary<string, string> toFeminine = articles.ToDictionary(p => p.Split(' ')[0], p => p.Split(' ')[1], StringComparer.Ordinal);
    private static readonly Dictionary<string, string> toMasculine = articles.ToDictionary(p => p.Split(' ')[1], p => p.Split(' ')[0], StringComparer.Ordinal);

    private static readonly string[] numbersM = { "zero", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove" };
    private static readonly string[] englishNumbers = { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine" };

    /// <summary>Masculine plurals that do not end in "os".</summary>
    private static readonly HashSet<string> masculine = new(StringComparer.OrdinalIgnoreCase)
    {
        "hostis", "sinais", "caças", "cruzadores", "invasores", "incursores", "agressores", "piratas", "motores", "deles", "destes", "desses",
        "tripulantes", "canhões", "saltadores", "bombardeiros", "interceptadores", "perseguidores", "vetores", "rastros", "colonizadores",
        "controle", "limite", "alcance", "dano",
        "contato", "sinal", "caça", "hostil", "alvo", "inimigo", "grupo", "reforço", "esquadrão", "esquadrões", "pelotão", "pelotões",
    };

    private static readonly HashSet<string> notNoun = new(StringComparer.OrdinalIgnoreCase)
    {
        "mais", "nas", "nos", "dos", "das", "às", "aos", "os", "as", "eles", "elas", "deles", "delas", "depois", "atrás", "três", "seis",
        "dois", "duas", "antes", "menos", "delas", "destes", "destas", "desses", "dessas", "pelos", "pelas", "através", "após",
    };

    private static readonly Regex counted = new(@"^(no|one|two|three|four|five|six|seven|eight|nine|\d+) (planet|moon|asteroid)s?$", RegexOptions.CultureInvariant);

    public static string Fill(string text, IReadOnlyDictionary<string, string> values)
    {
        var sb = new StringBuilder(text.Length + 24);
        int at = 0;
        bool? lastFeminine = null;   // the gender of a ship kind just written, for an {enemy} after it
        int lastEnd = -1;
        while (at < text.Length)
        {
            int open = text.IndexOf('{', at);
            int close = open < 0 ? -1 : text.IndexOf('}', open);
            if (close < 0)
            {
                sb.Append(text, at, text.Length - at);
                break;
            }
            sb.Append(text, at, open - at);
            string name = text.Substring(open + 1, close - open - 1);
            string value = values != null && values.TryGetValue(name, out var v) && !string.IsNullOrEmpty(v) ? v : "desconhecido";
            at = close + 1;
            bool percent = at < text.Length && text[at] == '%';
            bool? feminine = null;
            switch (name)
            {
                case "target":
                case "ally":
                    (value, feminine) = Kind(value);
                    if (feminine is bool k)
                    {
                        Agree(sb, k);
                    }
                    break;
                case "star":
                    value = stars.TryGetValue(value, out var star) ? star : value;
                    feminine = !value.StartsWith("buraco", StringComparison.OrdinalIgnoreCase);
                    Agree(sb, feminine.Value);
                    break;
                case "bodytype":
                    (value, bool fem) = Body(value);
                    feminine = fem;
                    Agree(sb, fem);
                    break;
                case "planets":
                case "moons":
                case "asteroids":
                    value = Counted(value);
                    break;
                case "enemy":
                case "other":
                {
                    string before = LastWord(sb);
                    bool f, plural;
                    if (lastFeminine is bool g && lastEnd == sb.ToString().TrimEnd().Length)
                    {
                        f = g;
                        plural = false;
                    }
                    else
                    {
                        plural = before.EndsWith('s');
                        f = !IsMasculine(before);
                    }
                    value = Enemy(value, f, plural);
                    break;
                }
                case "field":
                    value = Field(sb, value);
                    break;
                case "enemies":
                    value = Enemies(value);
                    break;
                case "creatures":
                    if (values != null && values.TryGetValue("count", out var one) && one == "1" && values.TryGetValue("creature", out var single) && !string.IsNullOrEmpty(single))
                    {
                        value = single;
                    }
                    break;
                case "count":
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
                    {
                        string rest = text.Substring(at);
                        string next = NextWord(rest);
                        bool f = next.Length > 0 && next[0] == '{' ? !(next.StartsWith("{creature") || next == "{enemies}") : !IsMasculine(next);
                        value = Number(n, f);
                        if (n == 1)
                        {
                            text = text.Substring(0, at) + Singular(rest);
                        }
                    }
                    break;
            }
            if (!percent && name != "count" && value.Length == 1 && char.IsDigit(value[0]))
            {
                value = Number(value[0] - '0', false);
            }
            if (value.Length > 0 && char.IsLower(value[0]) && SentenceStart(sb))
            {
                value = char.ToUpper(value[0], CultureInfo.InvariantCulture) + value.Substring(1);
            }
            sb.Append(value);
            lastFeminine = name is "target" ? feminine : null;
            lastEnd = sb.Length;
        }
        return sb.ToString();
    }

    /// <summary>
    /// "+10% Pesquisa de Reatores de Rajadas Magnéticas", the bonus of a discovery as our text has it, with the " from "
    /// where the mod cuts it. The names are the game's bonus names in Portuguese; without a known one it stays as it is.
    /// </summary>
    public static string SplitBonus(string bonus, IEnumerable<string> names)
    {
        int start = bonus.Length > 0 && bonus[0] is '+' or '-' ? bonus.IndexOf(' ') + 1 : 0;
        string best = null;
        foreach (string name in names)
        {
            if (!string.IsNullOrEmpty(name) && name.Length > (best?.Length ?? 0) && string.CompareOrdinal(bonus, start, name, 0, name.Length) == 0
                && string.CompareOrdinal(bonus, start + name.Length, " de ", 0, 4) == 0)
            {
                best = name;
            }
        }
        if (best == null)
        {
            return bonus;
        }
        int end = start + best.Length;
        return bonus.Substring(0, end) + " from " + bonus.Substring(end + 4);
    }

    private static readonly Dictionary<string, (string M, string F)> beforeField = new(StringComparer.Ordinal)
    {
        ["para"] = ("para o", "para a"), ["em"] = ("no", "na"), ["de"] = ("do", "da"),
    };

    /// <summary>A research area or another bonus takes its article after "para", "em" and "de": "para a pesquisa de reatores".</summary>
    private static string Field(StringBuilder sb, string value)
    {
        string first = value.Split(' ')[0];
        string before = LastWord(sb);
        if (sb.Length > 0 && sb[sb.Length - 1] == ' ' && first is not ("psyops" or "desconhecido") && beforeField.TryGetValue(before, out var with))
        {
            sb.Length -= before.Length + 1;
            sb.Append(IsMasculine(first) ? with.M : with.F).Append(first.EndsWith("as", StringComparison.Ordinal) ? "s " : " ");
        }
        return value;
    }

    // The window's tooltip (ModTexts), not the lines.

    /// <summary>What speaks: "Frigate", "Colony", "Fleet, three ships", "Human raider frigate" -> "Fragata incursora humana".</summary>
    public static string Label(string value)
    {
        const string fleet = "Fleet, ";
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }
        if (value == "Colony")
        {
            return "Colônia";
        }
        if (value == "Fleet")
        {
            return "Frota";
        }
        if (value.StartsWith(fleet, StringComparison.Ordinal) && value.IndexOf(" ship", StringComparison.Ordinal) is var ship and > 0)
        {
            string n = value.Substring(fleet.Length, ship - fleet.Length);
            return "Frota, " + CountWord(n) + (n == "one" ? " nave" : " naves");
        }
        string best = kinds.Keys.Where(k => value.EndsWith(k, StringComparison.OrdinalIgnoreCase)
            && (value.Length == k.Length || value[value.Length - k.Length - 1] == ' ')).MaxBy(k => k.Length);
        if (best == null)
        {
            return value;
        }
        var (text, feminine) = kinds[best];
        text = char.ToUpper(text[0], CultureInfo.InvariantCulture) + text.Substring(1);
        return value.Length == best.Length ? text : text + " " + Enemy(value.Substring(0, value.Length - best.Length - 1), feminine, plural: false);
    }

    /// <summary>The mod's "bold" (commander) -> "comando ousado".</summary>
    public static string Commander(string persona) => persona switch
    {
        "bold" => "comando ousado",
        "careful" => "comando cauteloso",
        "commanding" => "comando firme",
        "unsure" => "comando hesitante",
        "unruly" => "comando indisciplinado",
        "ruthless" => "comando implacável",
        _ => persona,
    };

    /// <summary>The mod's number words, for ships and messages (feminine): "two" -> "duas".</summary>
    public static string CountWord(string english) => Array.IndexOf(englishNumbers, english) is var n and >= 0 ? Number(n, feminine: true) : english;

    /// <summary>A ship kind in Portuguese and its gender; anything else (a ship's or a place's name) as it is.</summary>
    private static (string Text, bool? Feminine) Kind(string value)
    {
        if (kinds.TryGetValue(value, out var kind))
        {
            return (kind.Text, kind.Feminine);
        }
        // "We have encountered an abandoned X", as our own text has it: "nave abandonada (do tipo) escolta".
        const string abandoned = "nave abandonada ";
        if (value.StartsWith(abandoned, StringComparison.OrdinalIgnoreCase))
        {
            string rest = value.Substring(abandoned.Length);
            if (rest.StartsWith("do tipo ", StringComparison.OrdinalIgnoreCase))
            {
                rest = rest.Substring("do tipo ".Length);
            }
            if (kinds.TryGetValue(rest, out kind))
            {
                return (kind.Text, kind.Feminine);
            }
            if (feminineByText.TryGetValue(rest, out bool f))
            {
                return (rest, f);
            }
            return ("nave abandonada", true);
        }
        return (value, null);
    }

    private static (string Text, bool Feminine) Body(string value)
    {
        if (value is "asteroid" or "asteroide")
        {
            return ("asteroide", false);
        }
        string full = null;
        try
        {
            full = Orb?.Invoke(value);
        }
        catch
        {
            // The orb types are not there yet: the plain text below.
        }
        if (full != null && full.StartsWith("uma ", StringComparison.Ordinal))
        {
            return (full.Substring(4), true);
        }
        if (full != null && full.StartsWith("um ", StringComparison.Ordinal))
        {
            return (full.Substring(3), false);
        }
        return (value, value.StartsWith("lua", StringComparison.Ordinal) || value.StartsWith("anã", StringComparison.Ordinal));
    }

    private static string Counted(string value)
    {
        var m = counted.Match(value);
        if (!m.Success)
        {
            return value;
        }
        var (one, many, feminine) = m.Groups[2].Value switch
        {
            "planet" => ("planeta", "planetas", false),
            "moon" => ("lua", "luas", true),
            _ => ("asteroide", "asteroides", false),
        };
        string n = m.Groups[1].Value;
        if (n == "no")
        {
            return (feminine ? "nenhuma " : "nenhum ") + one;
        }
        int i = Array.IndexOf(englishNumbers, n);
        return i < 0 ? $"{n} {many}" : Number(i, feminine) + " " + (i == 1 ? one : many);
    }

    /// <summary>"Human raider" after its noun -> "incursoras humanas".</summary>
    private static string Enemy(string value, bool feminine, bool plural)
    {
        int space = value.LastIndexOf(' ');
        string race = value, kind = null;
        if (space > 0 && pirates.TryGetValue(value.Substring(space + 1), out var p))
        {
            race = value.Substring(0, space);
            kind = plural ? (feminine ? p.Fp : p.Mp) : (feminine ? p.Fs : p.Ms);
        }
        if (race == "Human")
        {
            race = (feminine ? "humana" : "humano") + (plural ? "s" : "");
        }
        return kind == null ? race : kind + " " + race;
    }

    /// <summary>"Human raiders" -> "incursores humanos"; "Teekans" -> "Teekan".</summary>
    private static string Enemies(string value)
    {
        int space = value.LastIndexOf(' ');
        if (space > 0 && piratePlurals.TryGetValue(value.Substring(space + 1), out var kind))
        {
            return Enemy(value.Substring(0, space) + " " + kind, feminine: false, plural: true);
        }
        if (value == "Humans")
        {
            return "humanos";
        }
        return racePlurals.Contains(value) ? value.Substring(0, value.Length - 1) : Enemy(value, feminine: false, plural: true);
    }

    private static string Number(int n, bool feminine)
    {
        if (n < 0 || n > 9)
        {
            return n.ToString(CultureInfo.InvariantCulture);
        }
        return feminine && n == 1 ? "uma" : feminine && n == 2 ? "duas" : numbersM[n];
    }

    private static bool IsMasculine(string word) =>
        masculine.Contains(word) || word.EndsWith("os", StringComparison.OrdinalIgnoreCase) || word.EndsWith("o", StringComparison.OrdinalIgnoreCase) && !word.EndsWith("ão", StringComparison.OrdinalIgnoreCase);

    /// <summary>Changes the article or determiner right before the value to its gender.</summary>
    private static void Agree(StringBuilder sb, bool feminine)
    {
        string word = LastWord(sb);
        if (word.Length == 0 || sb[sb.Length - 1] != ' ')
        {
            return;
        }
        if ((feminine ? toFeminine : toMasculine).TryGetValue(word.ToLowerInvariant(), out var other))
        {
            int start = sb.Length - 1 - word.Length;
            sb.Remove(start, word.Length);
            sb.Insert(start, char.IsUpper(word[0]) ? char.ToUpper(other[0], CultureInfo.InvariantCulture) + other.Substring(1) : other);
        }
    }

    private static string LastWord(StringBuilder sb)
    {
        int end = sb.Length;
        while (end > 0 && sb[end - 1] == ' ')
        {
            end--;
        }
        int start = end;
        while (start > 0 && (char.IsLetter(sb[start - 1]) || sb[start - 1] == '-'))
        {
            start--;
        }
        return sb.ToString(start, end - start);
    }

    private static string NextWord(string rest)
    {
        if (rest.Length < 2 || rest[0] != ' ')
        {
            return "";
        }
        if (rest[1] == '{')
        {
            int close = rest.IndexOf('}');
            return close < 0 ? "" : rest.Substring(1, close);
        }
        int end = 1;
        while (end < rest.Length && (char.IsLetter(rest[end]) || rest[end] == '-'))
        {
            end++;
        }
        return rest.Substring(1, end - 1);
    }

    /// <summary>The noun and adjectives after "um/uma", in the singular: "naves hostis se aproximando" -> "nave hostil se aproximando".</summary>
    private static string Singular(string rest)
    {
        var sb = new StringBuilder();
        int at = 0;
        while (at < rest.Length && rest[at] == ' ')
        {
            int end = at + 1;
            while (end < rest.Length && (char.IsLetter(rest[end]) || rest[end] == '-'))
            {
                end++;
            }
            string word = rest.Substring(at + 1, end - at - 1);
            if (word.Length < 3 || !word.EndsWith('s') || notNoun.Contains(word))
            {
                break;
            }
            sb.Append(' ').Append(One(word));
            at = end;
        }
        return sb.Append(rest, at, rest.Length - at).ToString();
    }

    private static string One(string word)
    {
        if (word.EndsWith("ais", StringComparison.Ordinal))
        {
            return word.Substring(0, word.Length - 2) + "l";
        }
        if (word.EndsWith("eis", StringComparison.Ordinal) || word.EndsWith("éis", StringComparison.Ordinal))
        {
            return word.Substring(0, word.Length - 3) + "el";
        }
        if (word.EndsWith("is", StringComparison.Ordinal))
        {
            return word.Substring(0, word.Length - 1) + "l";
        }
        if (word.EndsWith("ões", StringComparison.Ordinal))
        {
            return word.Substring(0, word.Length - 3) + "ão";
        }
        if (word.EndsWith("ores", StringComparison.Ordinal))
        {
            return word.Substring(0, word.Length - 2);
        }
        if (word.EndsWith("ns", StringComparison.Ordinal))
        {
            return word.Substring(0, word.Length - 2) + "m";
        }
        return word.Substring(0, word.Length - 1);
    }

    private static bool SentenceStart(StringBuilder sb)
    {
        for (int i = sb.Length - 1; i >= 0; i--)
        {
            char c = sb[i];
            if (!char.IsWhiteSpace(c) && c != '"')
            {
                return c is '.' or '!' or '?' or '/' or '…';
            }
        }
        return true;
    }
}
