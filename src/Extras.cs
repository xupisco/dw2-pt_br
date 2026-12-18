using System.Collections;
using System.Text.Json;
using DistantWorlds.Types;
using DistantWorlds.UI;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// The texts that do not come from GameText.txt or the data XMLs: loading-screen hints (Galaxy.HintText), race
/// dialog (DialogSystem.LoadFile), the Galactopedia (topics bound to GalactopediaDialog) and the tours
/// (UserInterfaceController.TourItems). Each is translated in memory after the game reads its English.
/// </summary>
internal static class Extras
{
    private static string root;
    private static Dictionary<string, string> hints = new();
    private static readonly Dictionary<string, string> titles = new();
    private static readonly Dictionary<string, string> titlesBack = new();
    private static readonly Dictionary<string, string> articles = new();
    /// <summary>"tour|step|field" -> (English, Portuguese)</summary>
    private static readonly Dictionary<string, (string En, string Pt)> tour = new();

    public static void Load(string textRoot)
    {
        root = textRoot;
        hints = ReadMap(Path.Combine(root, "Hints.json"));
        foreach (var (en, pt) in ReadMap(Path.Combine(root, "Galactopedia", "titles.json")))
        {
            titles[en] = pt;
            titlesBack[pt] = en;
        }
        string gal = Path.Combine(root, "Galactopedia");
        if (Directory.Exists(gal))
        {
            foreach (string file in Directory.GetFiles(gal, "*.txt", SearchOption.AllDirectories))
            {
                // GameConcepts\Characters.txt and GameScreens\Characters.txt share a title: keyed by folder too.
                string key = Path.GetFileName(Path.GetDirectoryName(file)) + "|" + Path.GetFileNameWithoutExtension(file);
                articles[key] = File.ReadAllText(file);
            }
        }
        string tourPath = Path.Combine(root, "Tour.json");
        if (File.Exists(tourPath))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(tourPath));
            foreach (var item in doc.RootElement.GetProperty("items").EnumerateArray())
            {
                string prefix = item.GetProperty("tour").GetString() + "|" + item.GetProperty("step").GetInt32() + "|";
                foreach (var p in item.EnumerateObject())
                {
                    if (p.Value.ValueKind == JsonValueKind.Array && p.Value.GetArrayLength() == 2)
                    {
                        tour[prefix + p.Name] = (p.Value[0].GetString(), p.Value[1].GetString());
                    }
                }
            }
        }
        Log.Info($"Extras: {hints.Count} hints, {titles.Count} Galactopedia titles, {articles.Count} articles, {tour.Count} tour texts");
    }

    public static void Install(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(Galaxy), nameof(Galaxy.LoadStaticBaseData)),
            postfix: new HarmonyMethod(typeof(Extras), nameof(TranslateHints)));
        harmony.Patch(AccessTools.Method(typeof(DialogSystem), nameof(DialogSystem.LoadFile)),
            postfix: new HarmonyMethod(typeof(Extras), nameof(AfterDialogFile)));
        harmony.Patch(AccessTools.Method(typeof(GalactopediaDialog), nameof(GalactopediaDialog.BindData)),
            prefix: new HarmonyMethod(typeof(Extras), nameof(BeforeGalactopedia)));
        harmony.Patch(AccessTools.Method(typeof(GalactopediaTopicList), nameof(GalactopediaTopicList.GetFirstByTitle)),
            prefix: new HarmonyMethod(typeof(Extras), nameof(TitleArgument)));
        harmony.Patch(AccessTools.Method(typeof(GalactopediaTopicList), nameof(GalactopediaTopicList.GetByTitles)),
            prefix: new HarmonyMethod(typeof(Extras), nameof(TitlesArgument)));
        harmony.Patch(AccessTools.Method(typeof(GalactopediaDialog), nameof(GalactopediaDialog.SetSelectedTopic), new[] { typeof(string) }),
            prefix: new HarmonyMethod(typeof(Extras), nameof(SelectedTitleArgument)));
        foreach (var show in AccessTools.GetDeclaredMethods(typeof(UserInterfaceController)).Where(m => m.Name == nameof(UserInterfaceController.ShowTourDialog)))
        {
            harmony.Patch(show, prefix: new HarmonyMethod(typeof(Extras), nameof(BeforeTour)));
        }
    }

    public static void TranslateHints()
    {
        var list = Galaxy.HintText;
        if (list == null || hints.Count == 0)
        {
            return;
        }
        int changed = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && hints.TryGetValue(list[i].Trim(), out string pt))
            {
                list[i] = pt;
                changed++;
            }
        }
        Log.Info($"Hints: {changed} of {list.Count} translated");
    }

    /// <summary>Race dialog: the game reads dialog\&lt;race&gt;.txt (key;text); our file of the same name wins key by key.</summary>
    private static void AfterDialogFile(string filePath, Dictionary<string, string> __result)
    {
        try
        {
            if (__result == null || string.IsNullOrEmpty(filePath))
            {
                return;
            }
            string ours = Path.Combine(root, "dialog", Path.GetFileName(filePath));
            if (!File.Exists(ours))
            {
                return;
            }
            var pt = Text.Parse(ours);
            int changed = 0;
            foreach (string key in __result.Keys.ToList())
            {
                if (pt.TryGetValue(key, out string text))
                {
                    __result[key] = text;
                    changed++;
                }
            }
            Log.Info($"Dialog {Path.GetFileName(filePath)}: {changed} of {__result.Count} lines translated");
        }
        catch (Exception e)
        {
            Log.Error($"Dialog {filePath}: {e.Message}");
        }
    }

    private static readonly HashSet<string> galLogged = new();

    /// <summary>Galactopedia topics: article text from our files, title from titles.json, related titles likewise.</summary>
    private static void BeforeGalactopedia(GalactopediaTopicList topics)
    {
        if (topics == null)
        {
            return;
        }
        int texts = 0, names = 0;
        foreach (var topic in topics)
        {
            if (topic == null || topic.IsCategoryHeading)
            {
                continue;
            }
            string en = titlesBack.TryGetValue(topic.Title ?? "", out string back) ? back : topic.Title;
            string folder = topic.Category.ToString();   // GameConcepts / GameScreens, as the folders
            if (en != null && articles.TryGetValue(folder + "|" + en, out string article) && topic.Text != article)
            {
                topic.Text = topic.Text != null && topic.Text.Contains("\r\n") ? article.Replace("\n", "\r\n") : article;
                texts++;
            }
            // Star and planet types: the game titles them "<type> <category>" ("Anã Branca Estrela").
            if (topic.RelatedItem is OrbType orbType && OrbNames.Lookup(orbType.Category.ToString(), orbType.OrbTypeId) is { } orbTitle && topic.Title != orbTitle)
            {
                topic.Title = orbTitle;
                names++;
            }
            else if (topic.Title != null && titles.TryGetValue(topic.Title, out string pt))
            {
                topic.Title = pt;
                names++;
            }
            if (topic.RelatedTopics != null)
            {
                for (int i = 0; i < topic.RelatedTopics.Count; i++)
                {
                    if (topic.RelatedTopics[i] != null && titles.TryGetValue(topic.RelatedTopics[i], out string rel))
                    {
                        topic.RelatedTopics[i] = rel;
                    }
                }
            }
            if (galLogged.Count < 3 && galLogged.Add(topic.Category.ToString()))
            {
                Log.Info($"Galactopedia sample: category {topic.Category}, title [{topic.Title}], text starts [{Short(topic.Text)}]");
            }
        }
        if (texts + names > 0)
        {
            Log.Info($"Galactopedia: {texts} articles and {names} titles translated ({topics.Count} topics)");
        }
    }

    private static void TitleArgument(ref string title)
    {
        if (title != null && titles.TryGetValue(title, out string pt))
        {
            title = pt;
        }
    }

    private static void TitlesArgument(ref List<string> topicTitles)
    {
        if (topicTitles == null)
        {
            return;
        }
        topicTitles = topicTitles.Select(t => t != null && titles.TryGetValue(t, out string pt) ? pt : t).ToList();
    }

    private static void SelectedTitleArgument(ref string topicTitle) => TitleArgument(ref topicTitle);

    /// <summary>Tours: step titles and texts, by tour title and step index, when the English is still the one translated.</summary>
    private static void BeforeTour(TourItem tourItem)
    {
        if (tourItem?.Steps == null)
        {
            return;
        }
        int i = 0, changed = 0;
        foreach (var step in tourItem.Steps)
        {
            string prefix = tourItem.Title + "|" + i++ + "|";
            if (tour.TryGetValue(prefix + "StepTitle", out var t) && Same(step.StepTitle, t.En))
            {
                step.StepTitle = t.Pt;
                changed++;
            }
            if (tour.TryGetValue(prefix + "MarkupText", out var m) && Same(step.MarkupText, m.En))
            {
                step.MarkupText = m.Pt;
                changed++;
            }
        }
        if (changed > 0)
        {
            Log.Info($"Tour [{tourItem.Title}]: {changed} texts translated");
        }
    }

    // Line by line: TourItems_SR.xml (Shadow Rising) indents every line of the same English as TourItems.xml.
    private static bool Same(string a, string b) => a != null && b != null && Lines(a) == Lines(b);

    private static string Lines(string s) =>
        string.Join("\n", s.Replace("\r\n", "\n").Split('\n').Select(l => l.Trim())).Trim();

    private static Dictionary<string, string> ReadMap(string path)
    {
        var map = new Dictionary<string, string>();
        if (!File.Exists(path))
        {
            Log.Warn("Not found: " + path);
            return map;
        }
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var p in doc.RootElement.EnumerateObject())
        {
            if (!p.Name.StartsWith('_') && p.Value.ValueKind == JsonValueKind.String)
            {
                map[p.Name] = p.Value.GetString();
            }
        }
        return map;
    }

    private static string Short(string s) => s == null ? "" : (s.Length <= 60 ? s : s.Substring(0, 60)).Replace("\r", "\\r").Replace("\n", "\\n");
}
