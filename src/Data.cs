using System.Collections;
using System.Reflection;
using System.Text.Json;
using DistantWorlds.Types;
using DistantWorlds2;
using HarmonyLib;

namespace DW2PtBr;

/// <summary>
/// Names and descriptions of the game's data (components, research, hulls, resources...), from text\data\*.json.
/// Each entry is type + id + field + the English it replaces. A value is only changed when the game's current
/// English matches, so DLC entries simply find nothing without the DLC, and entries whose English changed in a
/// game update are left alone (logged). The game keeps a static copy of the data and a copy in each galaxy,
/// which travels with the save: before a save the English goes back, so saves never carry our text.
/// </summary>
internal static class Data
{
    private sealed class Kind
    {
        public string Type;
        public string IdMember;
        /// <summary>id -> field -> English -> Portuguese</summary>
        public readonly Dictionary<string, Dictionary<string, Dictionary<string, string>>> Forward = new();
        /// <summary>id -> field -> Portuguese -> English</summary>
        public readonly Dictionary<string, Dictionary<string, Dictionary<string, string>>> Back = new();
    }

    private const string AnyId = "*";
    private static readonly Dictionary<string, Kind> kinds = new();
    private static readonly Dictionary<(Type, string), Func<object, object>> getters = new();
    private static readonly Dictionary<(Type, string), Action<object, object>> setters = new();
    private static readonly HashSet<string> loggedMismatch = new();
    private static readonly object gate = new();

    public static void Load(string folder)
    {
        if (!Directory.Exists(folder))
        {
            Log.Error("Data folder not found: " + folder);
            return;
        }
        // text\data\*.json are generated from the upstream translation; text\data\ours\*.json are ours. Same type: merged.
        foreach (string path in Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories).OrderBy(p => p.Length).ThenBy(p => p))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                var root = doc.RootElement;
                string typeName = root.GetProperty("type").GetString();
                if (!kinds.TryGetValue(typeName, out var kind))
                {
                    kind = new Kind { Type = typeName, IdMember = root.GetProperty("idMember").GetString() };
                }
                int entries = 0;
                foreach (var item in root.GetProperty("items").EnumerateArray())
                {
                    // "id": null matches any id by the English alone (items the game creates in code, with no XML).
                    var idElement = item.GetProperty("id");
                    string id = idElement.ValueKind switch { JsonValueKind.Number => idElement.GetRawText(), JsonValueKind.String => idElement.GetString(), _ => AnyId };
                    foreach (var p in item.EnumerateObject())
                    {
                        if (p.Name == "id" || p.Value.ValueKind != JsonValueKind.Array || p.Value.GetArrayLength() != 2)
                        {
                            continue;
                        }
                        string en = p.Value[0].GetString();
                        string pt = p.Value[1].GetString();
                        if (Core.Mark)
                        {
                            pt = "^" + pt;
                        }
                        Add(kind.Forward, id, p.Name, en, pt);
                        Add(kind.Back, id, p.Name, pt, en);
                        entries++;
                    }
                }
                kinds[kind.Type] = kind;
                Log.Info($"Data {kind.Type}: {entries} texts from {Path.GetRelativePath(folder, path)}");
            }
            catch (Exception e)
            {
                Log.Error($"Data file {Path.GetFileName(path)} could not be read: {e.Message}");
            }
        }
    }

    public static void Install(Harmony harmony)
    {
        var g = typeof(Galaxy);
        harmony.Patch(AccessTools.Method(g, nameof(Galaxy.LoadStaticBaseData)),
            postfix: new HarmonyMethod(typeof(Data), nameof(AfterLoadStatic)));
        harmony.Patch(AccessTools.Method(g, nameof(Galaxy.CopyStaticBaseDataToGalaxyInstance)),
            postfix: new HarmonyMethod(typeof(Data), nameof(AfterCopyToGalaxy)));
        harmony.Patch(AccessTools.Method(g, nameof(Galaxy.CopyGalaxyInstanceToStaticBaseData)),
            postfix: new HarmonyMethod(typeof(Data), nameof(AfterCopyToStatic)));
        harmony.Patch(AccessTools.Method(g, nameof(Galaxy.LoadApplyStaticBaseDataVariable)),
            postfix: new HarmonyMethod(typeof(Data), nameof(AfterLoadApplyVariable)));

        var d = typeof(DWGame);
        harmony.Patch(AccessTools.Method(d, nameof(DWGame.SaveGame)),
            prefix: new HarmonyMethod(typeof(Data), nameof(BeforeSave)), postfix: new HarmonyMethod(typeof(Data), nameof(AfterSaveGame)));
        harmony.Patch(AccessTools.Method(d, nameof(DWGame.BeginSaveGame)),
            prefix: new HarmonyMethod(typeof(Data), nameof(BeforeBeginSave)));
        harmony.Patch(AccessTools.Method(d, nameof(DWGame.EndSaveGame)),
            postfix: new HarmonyMethod(typeof(Data), nameof(AfterEndSave)));
        harmony.Patch(AccessTools.Method(d, nameof(DWGame.EndLoadGame)),
            postfix: new HarmonyMethod(typeof(Data), nameof(AfterEndLoad)));
        // A new game: the galaxy (its planets' bonuses, the events and facilities placed on them) is made after the
        // copies above, and nothing else translated it before the first autosave (seen 2026-12-02: "0 placed events;
        // 0 planet bonus names" until EndSaveGame).
        harmony.Patch(AccessTools.Method(d, nameof(DWGame.EndGenerateGame)),
            postfix: new HarmonyMethod(typeof(Data), nameof(AfterEndGenerate)));
        harmony.Patch(AccessTools.Method(d, nameof(DWGame.InitializeSinglePlayerGame)),
            prefix: new HarmonyMethod(typeof(Data), nameof(BeforeInitializeSinglePlayer)));
    }

    private static void AfterEndGenerate(DWGame __instance) => Apply(__instance.Galaxy, "after EndGenerateGame", forward: true);

    private static void BeforeInitializeSinglePlayer(Galaxy galaxy) => Apply(galaxy, "before InitializeSinglePlayerGame", forward: true);

    /// <summary>In case the game loaded its data before the mod started.</summary>
    public static void ApplyNow() => Apply(null, "at start", forward: true);

    private static void AfterLoadStatic() => Apply(null, "after LoadStaticBaseData", forward: true);

    private static void AfterCopyToGalaxy(Galaxy galaxy) => Apply(galaxy, "after CopyStaticBaseDataToGalaxyInstance", forward: true);

    private static void AfterCopyToStatic(Galaxy galaxy) => Apply(galaxy, "after CopyGalaxyInstanceToStaticBaseData", forward: true);

    private static void AfterLoadApplyVariable(Galaxy galaxy) => Apply(galaxy, "after LoadApplyStaticBaseDataVariable", forward: true);

    private static void BeforeSave(DWGame __instance, string filePath) => Apply(__instance.Galaxy, $"before SaveGame {Path.GetFileName(filePath)} (thread {Environment.CurrentManagedThreadId})", forward: false);

    private static void AfterSaveGame() => Log.Info($"SaveGame returned (thread {Environment.CurrentManagedThreadId})");

    private static void BeforeBeginSave(DWGame __instance, string filePath) => Apply(__instance.Galaxy, $"before BeginSaveGame {Path.GetFileName(filePath)} (thread {Environment.CurrentManagedThreadId})", forward: false);

    private static void AfterEndSave(DWGame __instance) => Apply(__instance.Galaxy, $"after EndSaveGame (thread {Environment.CurrentManagedThreadId})", forward: true);

    private static void AfterEndLoad(DWGame __instance) => Apply(__instance.Galaxy, "after EndLoadGame", forward: true);

    /// <summary>Translates (forward) or puts the English back, in the static data and, when given, in the galaxy's copies.</summary>
    private static void Apply(Galaxy galaxy, string when, bool forward)
    {
        if (kinds.Count == 0)
        {
            return;
        }
        lock (gate)
        {
            try
            {
                int changed = 0, already = 0, other = 0;
                foreach (var field in typeof(Galaxy).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance))
                {
                    if (!field.IsStatic && galaxy == null)
                    {
                        continue;
                    }
                    var itemType = ItemType(field.FieldType);
                    if (itemType == null || !kinds.TryGetValue(itemType.Name, out var kind))
                    {
                        continue;
                    }
                    if (field.GetValue(field.IsStatic ? null : galaxy) is not IEnumerable list)
                    {
                        continue;
                    }
                    foreach (object item in list)
                    {
                        if (item != null)
                        {
                            ApplyItem(kind, item, forward, ref changed, ref already, ref other);
                        }
                    }
                }
                // Events placed in the galaxy (ruins and the like, at the game's start) keep their own copy on the planet
                // or its facility, saved with the game: "An Ancient Colony" stayed in English (2026-12-01).
                int placed = 0;
                if (galaxy != null && kinds.TryGetValue(nameof(GameEvent), out var events))
                {
                    void Each(GameEventList list)
                    {
                        if (list == null)
                        {
                            return;
                        }
                        foreach (var ev in list.ToArray())
                        {
                            if (ev != null)
                            {
                                placed++;
                                ApplyItem(events, ev, forward, ref changed, ref already, ref other);
                            }
                        }
                    }
                    foreach (var orb in galaxy.Orbs?.ToArray() ?? Array.Empty<Orb>())
                    {
                        if (orb == null)
                        {
                            continue;
                        }
                        Each(orb.GameEvents);
                        foreach (var facility in orb.Facilities?.ToArray() ?? Array.Empty<PlanetaryFacility>())
                        {
                            Each(facility?.GameEvents);
                        }
                    }
                    // The game keeps copies on other things too: the Ghost Fleet's "Ancient Orders" (placed at the start,
                    // triggered at first contact) stayed in English (2026-12-03). Counted per holder in the log.
                    var where = new List<string>();
                    void Holders<T>(string name, IEnumerable<T> items, Func<T, GameEventList> events)
                    {
                        int before = placed;
                        foreach (var x in items?.ToArray() ?? Array.Empty<T>())
                        {
                            if (x != null)
                            {
                                Each(events(x));
                            }
                        }
                        if (placed > before)
                        {
                            where.Add($"{name} {placed - before}");
                        }
                    }
                    Holders("empires", galaxy.Empires, e => e.GameEvents);
                    Holders("ships", galaxy.Ships, s => s.GameEvents);
                    Holders("space items", galaxy.SpaceItems, s => s.GameEvents);
                    Holders("creatures", galaxy.Creatures, c => c.GameEvents);
                    Holders("artifacts", galaxy.Artifacts, a => a.GameEvents);
                    Holders("characters", galaxy.Characters, c => c.GameEvents);
                    if (where.Count > 0)
                    {
                        Log.Info($"Placed events beyond planets and facilities: {string.Join(", ", where)}");
                    }
                }
                // Atuuk empires keep their own copy of the race's Great Directions (Empire.Directions), saved with the
                // game: matched by English text against the race's "EmpireDirections#N.<field>" entries.
                int directions = 0;
                if (galaxy != null && kinds.TryGetValue(nameof(Race), out var races))
                {
                    var map = forward ? races.Forward : races.Back;
                    string Swap(string text, string member)
                    {
                        string current = Normalize(text);
                        if (current == null)
                        {
                            return text;
                        }
                        foreach (var fields in map.Values)
                        {
                            foreach (var (name, values) in fields)
                            {
                                if (name.StartsWith("EmpireDirections#") && name.EndsWith(member) && values.TryGetValue(current, out string replacement))
                                {
                                    directions++;
                                    return replacement;
                                }
                            }
                        }
                        return text;
                    }
                    foreach (var empire in galaxy.Empires?.ToArray() ?? Array.Empty<Empire>())
                    {
                        foreach (var direction in empire?.Directions?.ToArray() ?? Array.Empty<EmpireDirection>())
                        {
                            if (direction != null)
                            {
                                direction.DescriptionBonuses = Swap(direction.DescriptionBonuses, ".DescriptionBonuses");
                                direction.DescriptionObjective = Swap(direction.DescriptionObjective, ".DescriptionObjective");
                            }
                        }
                    }
                }
                int bonuses = PlanetBonuses.Apply(galaxy, forward);
                int facilities = FacilityNames.Apply(galaxy, forward);
                int ruins = RuinLocations.Apply(galaxy, forward);
                Log.Info($"Data {(forward ? "translated" : "English restored")} {when}: {changed} changed, {already} already done, {other} with other text; {placed} placed events; {directions} empire directions; {bonuses} planet bonus names; {facilities} facility names; {ruins} ruin locations");
            }
            catch (Exception e)
            {
                Log.Error($"Data {when} failed: {e}");
            }
        }
    }

    private static void ApplyItem(Kind kind, object item, bool forward, ref int changed, ref int already, ref int other)
    {
        var type = item.GetType();
        if (Getter(type, kind.IdMember)?.Invoke(item) is not { } idValue)
        {
            return;
        }
        string id = Convert.ToString(idValue, System.Globalization.CultureInfo.InvariantCulture);
        var map = forward ? kind.Forward : kind.Back;
        var reverse = forward ? kind.Back : kind.Forward;
        if (!map.TryGetValue(id, out var fields) && !map.TryGetValue(AnyId, out fields))
        {
            return;
        }
        foreach (var (fieldName, values) in fields)
        {
            // "FeatureExplanations#1": the second string of a list field.
            Func<object, object> get;
            Action<object, object> set;
            // "TriggerActions#1.Description": a field of the second item of a list field.
            int hash = fieldName.IndexOf('#');
            int dot = hash > 0 ? fieldName.IndexOf('.', hash) : -1;
            if (hash > 0 && dot > hash)
            {
                var getList = Getter(type, fieldName.Substring(0, hash));
                int index = int.Parse(fieldName.Substring(hash + 1, dot - hash - 1));
                string member = fieldName.Substring(dot + 1);
                if (getList == null)
                {
                    continue;
                }
                object Sub(object o) => getList(o) is IList l && index < l.Count ? l[index] : null;
                get = o => Sub(o) is { } s ? Getter(s.GetType(), member)?.Invoke(s) : null;
                set = (o, v) => { if (Sub(o) is { } s) { Setter(s.GetType(), member)?.Invoke(s, v); } };
            }
            else if (hash > 0)
            {
                var getList = Getter(type, fieldName.Substring(0, hash));
                int index = int.Parse(fieldName.Substring(hash + 1));
                if (getList == null)
                {
                    continue;
                }
                get = o => getList(o) is IList l && index < l.Count ? l[index] : null;
                set = (o, v) => ((IList)getList(o))[index] = v;
            }
            else
            {
                get = Getter(type, fieldName);
                set = Setter(type, fieldName);
            }
            if (get == null || set == null)
            {
                continue;
            }
            string current = Normalize(get(item) as string);
            if (current == null)
            {
                continue;
            }
            if (values.TryGetValue(current, out string replacement))
            {
                set(item, replacement);
                changed++;
            }
            else if (reverse.TryGetValue(id, out var rf) && rf.TryGetValue(fieldName, out var rv) && rv.ContainsKey(current))
            {
                already++;
            }
            else
            {
                other++;
                string key = $"{kind.Type} {id} {fieldName}";
                if (forward && loggedMismatch.Add(key) && loggedMismatch.Count <= 200)
                {
                    Log.Info($"  other text: {key} = [{Short(current)}]");
                }
            }
        }
    }

    /// <summary>The item type of a list field: ComponentDefinitionList -> ComponentDefinition.</summary>
    private static Type ItemType(Type listType)
    {
        if (listType == typeof(string) || !typeof(IEnumerable).IsAssignableFrom(listType))
        {
            return null;
        }
        foreach (var i in listType.GetInterfaces().Append(listType))
        {
            if (i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                return i.GetGenericArguments()[0];
            }
        }
        return null;
    }

    private static Func<object, object> Getter(Type type, string name)
    {
        if (getters.TryGetValue((type, name), out var g))
        {
            return g;
        }
        var prop = AccessTools.Property(type, name);
        var field = prop == null ? AccessTools.Field(type, name) : null;
        g = prop?.GetMethod != null ? prop.GetValue : field != null ? field.GetValue : null;
        getters[(type, name)] = g;
        return g;
    }

    private static Action<object, object> Setter(Type type, string name)
    {
        if (setters.TryGetValue((type, name), out var s))
        {
            return s;
        }
        var prop = AccessTools.Property(type, name);
        var field = prop == null ? AccessTools.Field(type, name) : null;
        s = prop?.SetMethod != null ? prop.SetValue : field != null && !field.IsInitOnly ? field.SetValue : null;
        if (s == null)
        {
            Log.Warn($"{type.Name}.{name} cannot be written");
        }
        setters[(type, name)] = s;
        return s;
    }

    private static void Add(Dictionary<string, Dictionary<string, Dictionary<string, string>>> map, string id, string field, string from, string to)
    {
        if (!map.TryGetValue(id, out var fields))
        {
            map[id] = fields = new();
        }
        if (!fields.TryGetValue(field, out var values))
        {
            fields[field] = values = new();
        }
        values[from] = to;
    }

    private static string Normalize(string s) => s?.Replace("\r\n", "\n").Replace('\r', '\n');

    private static string Short(string s) => s.Length <= 80 ? s.Replace("\n", "\\n") : s.Substring(0, 80).Replace("\n", "\\n") + "...";
}
