using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using DistantWorlds.Types;
using DistantWorlds2;
using HarmonyLib;
using Stride.Core.Mathematics;
using Stride.Graphics;
using Stride.Input;

namespace DW2PtBr;

/// <summary>
/// Development only (ptbr.json "pick": true). With the mouse over a text, Ctrl+Alt+K notes it in
/// marcados.txt next to the log: the Portuguese, its game text keys and English, whether it runs past its box or over
/// another text, and which game code drew it. The key arms one frame of recording in DrawingHelper's string methods
/// (every other frame they return at once); the next update picks the texts under the mouse.
/// </summary>
internal static class Picker
{
    private sealed record Drawn(string Text, RectangleF Rect, float Width, float BoxWidth, bool Wraps, string Method, string Caller);

    private sealed class Args
    {
        public int Text = -1, Font = -1, FontSize = -1, Bold = -1, Position = -1, X = -1, Y = -1, Center = -1,
            Start = -1, Left = -1, MaxSize = -1, MaxWidth = -1, Width = -1, Rectangle = -1, Alignment = -1;
        public bool Wraps;
    }

    private static readonly Dictionary<MethodBase, Args> methods = new();
    private static readonly List<Drawn> drawn = new();
    private static readonly object gate = new();
    private static readonly Regex markup = new(@"\[/?[A-Za-z]+[^\]]*\]", RegexOptions.CultureInvariant);
    private static volatile bool recording;
    private static int waitUpdates;
    private static Vector2 mouse;
    private static string mouseNote;
    // Ctrl+Alt: F1-F12 are the game's screens (F8 switched the menu), Ctrl+digit assigns hotkeys, and the game takes
    // its letter keys (C, F, M, U, X, Y) even with Ctrl+Alt (Ctrl+Alt+M noted nothing). UI Themes uses
    // Ctrl+Alt with S, +, - and 0.
    private const Keys PickKey = Keys.K;
    /// <summary>Every text on screen that runs past its box or over another text: for boxes the mouse cannot reach
    /// (a research project's tooltip lives only while the mouse is on the project).</summary>
    private const Keys SweepKey = Keys.T;
    private static bool sweep;
    private static Dictionary<string, string> english;

    public static void Install(Harmony harmony)
    {
        var postfix = new HarmonyMethod(typeof(Picker), nameof(AfterDraw));
        foreach (var m in AccessTools.GetDeclaredMethods(typeof(DrawingHelper)))
        {
            var ps = m.GetParameters();
            // Not the ones with out/ref parameters: Harmony writes __args back into them after the postfix, with the
            // values from before the call. The out maximumX of DrawStringDropShadowWordWrapWithSize came back 0 and
            // every tooltip in the main menu wrapped one word per line (2026-12-02).
            if (!m.IsStatic || m.Name.StartsWith("Measure", StringComparison.Ordinal) || ps.Any(p => p.ParameterType.IsByRef)
                || !ps.Any(p => p.Name == "text" && p.ParameterType == typeof(string)))
            {
                continue;
            }
            var a = new Args { Wraps = m.Name.Contains("WordWrap") || m.Name.Contains("Markup") };
            for (int i = 0; i < ps.Length; i++)
            {
                switch (ps[i].Name)
                {
                    case "text": a.Text = i; break;
                    case "font" when ps[i].ParameterType == typeof(SpriteFont): a.Font = i; break;
                    case "fontSize": a.FontSize = i; break;
                    case "fontIsBold": a.Bold = i; break;
                    case "position": a.Position = i; break;
                    case "x": a.X = i; break;
                    case "y": a.Y = i; break;
                    case "centerPosition": a.Center = i; break;
                    case "startPoint": a.Start = i; break;
                    case "left": a.Left = i; break;
                    case "maximumSize": a.MaxSize = i; break;
                    case "maximumWidth": a.MaxWidth = i; break;
                    case "width": a.Width = i; break;
                    case "rectangle" when !ps[i].IsOut: a.Rectangle = i; break;
                    case "alignment": a.Alignment = i; break;
                }
            }
            methods[m] = a;
            harmony.Patch(m, postfix: postfix);
        }
        harmony.Patch(AccessTools.Method(typeof(DWGame), "Update"), postfix: new HarmonyMethod(typeof(Picker), nameof(AfterUpdate)));
        Log.Info($"Picker: {methods.Count} drawing methods watched; Ctrl+Alt+{PickKey} notes the text under the mouse, Ctrl+Alt+{SweepKey} every text past its box or over another; notes go to marcados.txt");
    }

    private static void AfterUpdate(DWGame __instance)
    {
        try
        {
            var input = __instance.Input;
            if (input == null || !input.HasKeyboard)
            {
                return;
            }
            if (recording)
            {
                bool any;
                lock (gate)
                {
                    any = drawn.Count > 0;
                }
                if (any)
                {
                    recording = false;
                    if (sweep)
                    {
                        Sweep();
                    }
                    else
                    {
                        Pick();
                    }
                }
                else if (--waitUpdates <= 0)
                {
                    recording = false;
                    Log.Warn("Picker: no text drawn after the key");
                }
                return;
            }
            bool chord = (input.IsKeyDown(Keys.LeftCtrl) || input.IsKeyDown(Keys.RightCtrl)) && (input.IsKeyDown(Keys.LeftAlt) || input.IsKeyDown(Keys.RightAlt));
            bool one = chord && input.IsKeyPressed(PickKey), all = chord && input.IsKeyPressed(SweepKey);
            if ((one || all) && input.HasMouse)
            {
                sweep = all;
                mouse = input.AbsoluteMousePosition;
                mouseNote = $"mouse {mouse.X:0},{mouse.Y:0} (relative {input.MousePosition.X:0.000},{input.MousePosition.Y:0.000})";
                lock (gate)
                {
                    drawn.Clear();
                }
                waitUpdates = 10;
                recording = true;
            }
        }
        catch (Exception e)
        {
            recording = false;
            Log.Error("Picker: " + e.Message);
        }
    }

    private static void AfterDraw(MethodBase __originalMethod, object[] __args)
    {
        if (!recording)
        {
            return;
        }
        try
        {
            if (!methods.TryGetValue(__originalMethod, out var a) || __args[a.Text] is not string text || text.Length == 0)
            {
                return;
            }
            var font = a.Font >= 0 ? __args[a.Font] as SpriteFont
                : a.FontSize >= 0 && a.Bold >= 0 ? UserInterfaceHelper.SelectFont((FontSize)__args[a.FontSize], (bool)__args[a.Bold]) : null;
            string plain = a.Wraps ? markup.Replace(text, "") : text;
            Vector2 size = font != null ? font.MeasureString(plain) : new Vector2(plain.Length * 7f, 16f);
            float lineHeight = font != null ? font.MeasureString("Ag").Y : 16f;

            float x = 0, y = 0, box = -1;
            if (a.Position >= 0) { var p = (Vector2)__args[a.Position]; x = p.X; y = p.Y; }
            else if (a.Center >= 0) { var p = (Vector2)__args[a.Center]; x = p.X - size.X / 2; y = p.Y - size.Y / 2; }
            else if (a.Start >= 0) { var p = (Vector2)__args[a.Start]; x = a.Left >= 0 ? Convert.ToSingle(__args[a.Left]) : p.X; y = p.Y; }
            else if (a.Rectangle >= 0) { var r = (RectangleF)__args[a.Rectangle]; x = r.X; y = r.Y; box = r.Width; }
            else if (a.X >= 0 && a.Y >= 0) { x = Convert.ToSingle(__args[a.X]); y = Convert.ToSingle(__args[a.Y]); }
            if (a.MaxSize >= 0) { box = ((Vector2)__args[a.MaxSize]).X; }
            else if (a.MaxWidth >= 0) { box = Convert.ToSingle(__args[a.MaxWidth]); }
            else if (a.Width >= 0) { box = Convert.ToSingle(__args[a.Width]); }

            RectangleF rect;
            if (a.Wraps && box > 0)
            {
                int lines = Math.Max(1, (int)Math.Ceiling(size.X / box)) + plain.Count(c => c == '\n');
                rect = new RectangleF(x, y, Math.Min(size.X, box), Math.Max(size.Y, lines * lineHeight));
            }
            else
            {
                float left = x;
                if (box > 0 && a.Alignment >= 0)
                {
                    string align = __args[a.Alignment]?.ToString();
                    left = align == "Right" ? x + box - size.X : align == "Center" ? x + (box - size.X) / 2 : x;
                }
                rect = new RectangleF(left, y, size.X, size.Y);
            }
            var entry = new Drawn(text, rect, size.X, box, a.Wraps, __originalMethod.Name, Caller());
            lock (gate)
            {
                if (drawn.Count < 20000)
                {
                    drawn.Add(entry);
                }
            }
        }
        catch
        {
        }
    }

    private static string Caller()
    {
        var names = new StackTrace(2, false).GetFrames()
            .Select(f => f.GetMethod())
            .Where(m => m?.DeclaringType != null
                && m.DeclaringType != typeof(DrawingHelper)
                && !m.DeclaringType.FullName.StartsWith("DW2PtBr", StringComparison.Ordinal)
                && !m.DeclaringType.FullName.StartsWith("HarmonyLib", StringComparison.Ordinal)
                && !m.Name.Contains("_Patch", StringComparison.Ordinal))
            .Take(5)
            .Select(m => $"{m.DeclaringType.Name}.{m.Name}");
        return string.Join(" < ", names);
    }

    private static void Pick()
    {
        List<Drawn> all;
        lock (gate)
        {
            all = drawn.ToList();
            drawn.Clear();
        }
        var under = all.Where(d => d.Rect.Contains(mouse)).OrderBy(d => d.Rect.Width * d.Rect.Height).ToList();
        bool nearest = under.Count == 0;
        if (nearest)
        {
            under = all.OrderBy(d => Distance(d.Rect, mouse)).Take(3).ToList();
        }
        // A method with the box's width often draws through another without it (DrawStringDropShadow with a
        // maximum size, then DrawString): the same text is in the frame twice. The one that knows the box tells
        // whether the text runs past it.
        var picked = under.GroupBy(d => d.Text).Select(g => g.First()).Take(3)
            .Select(d => all.FirstOrDefault(o => o.Text == d.Text && o.BoxWidth > 0 && Overlap(o.Rect, d.Rect) > 0) ?? d)
            .ToList();

        var sb = new StringBuilder();
        sb.AppendLine($"== {DateTime.Now:yyyy-MM-dd HH:mm:ss}  {mouseNote}, {all.Count} texts drawn{(nearest ? ", none under the mouse: nearest ones" : "")}");
        foreach (var d in picked)
        {
            Describe(sb, d, all);
        }
        Write(sb);
        Brief(picked.Count == 0 ? "Nada anotado" : $"Anotado: {Short(Clean(picked[0].Text))}{(nearest ? " (mais próximo)" : "")}");
    }

    /// <summary>Ctrl+Alt+T: every one-line text in the frame that runs past its box or lies over another text.</summary>
    private static void Sweep()
    {
        List<Drawn> all;
        lock (gate)
        {
            all = drawn.ToList();
            drawn.Clear();
        }
        var found = all.Where(d => !d.Wraps && !Rotated(d) && (RunsPast(d) || OverOthers(d, all).Any()))
            .GroupBy(d => d.Text).Select(g => g.First())
            .OrderBy(d => d.Rect.Y).ThenBy(d => d.Rect.X).ToList();
        var sb = new StringBuilder();
        sb.AppendLine($"== {DateTime.Now:yyyy-MM-dd HH:mm:ss}  Ctrl+Alt+T (whole screen), {mouseNote}, {all.Count} texts drawn, {found.Count} past their box or over another text");
        foreach (var d in found)
        {
            Describe(sb, d, all);
        }
        Write(sb);
        Brief($"Anotados {found.Count} textos");
    }

    private static bool RunsPast(Drawn d) => !d.Wraps && d.BoxWidth > 0 && d.Width > d.BoxWidth + 1;

    /// <summary>Texts the same game code drew (a label over its value in one table). Texts of different panels cross
    /// where one panel lies over another (the message list under the research screen), and rotated texts (the side
    /// tabs) are measured as if level: neither counts.</summary>
    private static IEnumerable<Drawn> OverOthers(Drawn d, List<Drawn> all) =>
        all.Where(o => o.Text != d.Text && !o.Wraps && !Rotated(o) && o.Caller == d.Caller && Overlap(o.Rect, d.Rect) > 2);

    private static bool Rotated(Drawn d) => d.Method.Contains("Rotated", StringComparison.Ordinal);

    private static void Describe(StringBuilder sb, Drawn d, List<Drawn> all)
    {
        string clean = Clean(d.Text);
        sb.AppendLine($"PT: {Flat(clean)}");
        var keys = Text.KeysOf(clean).Take(3).ToList();
        if (keys.Count == 0)
        {
            // A heading the game wraps itself is drawn a line at a time ("Velocidade e" / "Manobrabilidade"): the
            // lines above and below it in the same column, drawn by the same code, make the whole text back.
            string whole = Whole(d, all);
            if (whole != d.Text)
            {
                keys = Text.KeysOf(Clean(whole)).Take(3).ToList();
                if (keys.Count > 0)
                {
                    sb.AppendLine($"   one line of: {Flat(Clean(whole))}");
                }
            }
        }
        if (keys.Count == 0)
        {
            sb.AppendLine("   (no game text key with exactly this text)");
        }
        foreach (string k in keys)
        {
            sb.AppendLine($"   key {k}  EN: {Flat(English(k) ?? "?")}");
        }
        string fit = d.BoxWidth > 0
            ? $"{d.Width:0} px in a box of {d.BoxWidth:0} px{(RunsPast(d) ? ": RUNS PAST THE BOX" : "")}"
            : $"{d.Width:0} px, no box";
        sb.AppendLine($"   {clean.Length} chars, {fit}; at {d.Rect.X:0},{d.Rect.Y:0}");
        var over = OverOthers(d, all).Select(o => Flat(Clean(o.Text))).Distinct().Take(3).ToList();
        if (over.Count > 0)
        {
            sb.AppendLine($"   over: {string.Join(" | ", over.Select(o => "\"" + o + "\""))}");
        }
        sb.AppendLine($"   drawn by {d.Method} < {d.Caller}");
    }

    /// <summary>The lines stacked right above and below this one, same column and drawing code, joined.</summary>
    private static string Whole(Drawn d, List<Drawn> all)
    {
        var column = all.Where(o => o.Caller == d.Caller && o.BoxWidth == d.BoxWidth
                && Math.Abs((o.Rect.X + o.Rect.Width / 2) - (d.Rect.X + d.Rect.Width / 2)) < Math.Max(4, d.BoxWidth / 2))
            .GroupBy(o => o.Rect.Y).Select(g => g.First()).OrderBy(o => o.Rect.Y).ToList();
        int at = column.FindIndex(o => o.Text == d.Text && o.Rect.Y == d.Rect.Y);
        if (at < 0)
        {
            return d.Text;
        }
        int first = at, last = at;
        while (first > 0 && column[first].Rect.Y - column[first - 1].Rect.Y <= column[first - 1].Rect.Height * 1.3f)
        {
            first--;
        }
        while (last < column.Count - 1 && column[last + 1].Rect.Y - column[last].Rect.Y <= column[last].Rect.Height * 1.3f)
        {
            last++;
        }
        return string.Join(" ", column.Skip(first).Take(last - first + 1).Select(o => o.Text.Trim()));
    }

    private static void Write(StringBuilder sb)
    {
        sb.AppendLine();
        try
        {
            File.AppendAllText(Path.Combine(Core.OutDir, "marcados.txt"), sb.ToString());
        }
        catch (Exception e)
        {
            Log.Error("Picker: could not write marcados.txt: " + e.Message);
        }
    }

    private static string English(string key)
    {
        if (english == null)
        {
            try
            {
                string gameDir = Path.GetDirectoryName(typeof(DWGame).Assembly.Location) ?? AppContext.BaseDirectory;
                english = Text.Parse(Path.Combine(gameDir, "data", "GameText.txt"));
            }
            catch
            {
                english = new Dictionary<string, string>();
            }
        }
        return english.TryGetValue(key, out string en) ? en : null;
    }

    private static void Brief(string text)
    {
        try
        {
            if ((Galaxy.Game as DWGame)?.Renderer is ScaledRenderer renderer)
            {
                renderer.SetBriefMessage(text, 2.5f);
            }
        }
        catch
        {
        }
    }

    private static string Clean(string s) => s.TrimStart('^', '~');

    private static string Flat(string s) => s.Replace("\r", "").Replace("\n", "\\n");

    private static string Short(string s) => s.Length <= 50 ? s : s.Substring(0, 50) + "…";

    private static float Distance(RectangleF r, Vector2 p)
    {
        float dx = Math.Max(Math.Max(r.Left - p.X, 0), p.X - r.Right);
        float dy = Math.Max(Math.Max(r.Top - p.Y, 0), p.Y - r.Bottom);
        return dx * dx + dy * dy;
    }

    private static float Overlap(RectangleF a, RectangleF b)
    {
        float w = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left);
        float h = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top);
        // Two stacked lines touch by their line spacing (the date over "(Pausado)"): only an overlap of at least
        // half the lower one's height counts.
        return w > 0 && h >= Math.Min(a.Height, b.Height) / 2 ? Math.Min(w, h) : 0;
    }
}
