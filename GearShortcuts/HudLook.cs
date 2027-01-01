using System.Numerics;
using System.Xml.Linq;
using ChaosGate;

namespace HudLook;

/// <summary>
/// Draws boxes that fit in with Custom HUD's menus. Custom HUD shares its look and colours with other plugins under
/// "ChaosGate.HudTheme"; without it there is nothing to match and the plugin keeps the game's own look.
/// Places are on the game's 512 x 448 menu canvas.
/// </summary>
internal static class Look
{
    public static readonly Vector4 White = Rgb(0xF4F4F4), Gold = Rgb(0xF6C63A), Grey = Rgb(0x8A8A8A);
    private static readonly Vector4 Ink = new(0, 0, 0, 1);

    private static float[]? _theme;
    private static bool _classic = true;
    private static Vector4 _fill, _shine, _rim, _pick;
    private static int _aspect = -1;
    private static double _nextRead;

    private static readonly Vector2[] Wedge = new Vector2[3], Shape = new Vector2[8];

    private static Vector2 _size;
    private static bool _wide;
    private static float _menu = 1;

    /// <summary>Draws over the other plugins' windows; turn it off again.</summary>
    public static bool Over { get; set; }

    /// <summary>One unit of Custom HUD's own menu sizes, in pixels.</summary>
    public static float S { get; private set; } = 1;

    /// <summary>Custom HUD is running; also takes over its colours.</summary>
    public static bool Shared
    {
        get
        {
            if (AppDomain.CurrentDomain.GetData("ChaosGate.HudTheme") is not float[] { Length: 17 } theme) return false;
            if (!ReferenceEquals(theme, _theme)) Colours(_theme = theme);
            return true;
        }
    }

    // [0] 1 = Classic, 0 = Plate; [1] 0 = no tint, 1 = accent, 2 = accent and menu colours; accent, edge, plate, tab, line
    private static void Colours(float[] t)
    {
        Vector4 At(int i) => new(t[i], t[i + 1], t[i + 2], 1);
        _classic = t[0] != 0;
        var accent = At(2);
        if (_classic)
        {
            (_fill, _shine, _rim, _pick) = (Rgb(0x16566A), Rgb(0x4CB8D0), Rgb(0xA8E8F4), Rgb(0xC8A048));
            if (t[1] == 1) (_fill, _shine, _rim, _pick) = (Tint(_fill, accent), Tint(_shine, accent), Tint(_rim, accent), accent);
            if (t[1] == 2) (_fill, _shine, _rim, _pick) = (At(8), Solid(Vector4.Min(At(11) * 1.5f, Vector4.One)), Solid(Vector4.Lerp(At(14), Vector4.One, 0.6f)), At(14));
        }
        else
        {
            (_fill, _shine, _rim, _pick) = (Rgb(0x0B0607), Rgb(0x520D13), Rgb(0xA8A49C), Rgb(0xC09A50));
            if (t[1] == 1) (_fill, _shine, _rim, _pick) = (Vector4.Lerp(_fill, accent, 0.05f), Vector4.Lerp(_fill, accent, 0.3f), Vector4.Lerp(_rim, accent, 0.55f), accent);
            if (t[1] == 2) (_fill, _shine, _rim, _pick) = (At(8), Vector4.Lerp(At(8), At(11), 0.5f), At(14), At(14));
        }
    }

    /// <summary>Starts a layer over the menus. wide and menuScale are the game's settings (menu +0x5379 and +0x5198). End it with <see cref="End"/>.</summary>
    public static bool Begin(string name, bool wide, float menuScale, double now)
    {
        if (now >= _nextRead)
        {
            _nextRead = now + 5;
            ReadAspect();
        }
        _size = Ui.DisplaySize;
        _wide = wide;
        _menu = menuScale is >= 0.25f and <= 4f ? menuScale : 1;
        View(out _, out _, out var height);
        S = height / 448f * 0.78f * _menu;
        Ui.SetNextWindowPos(Vector2.Zero, Cond.Always);
        Ui.SetNextWindowSize(_size, Cond.Always);
        Ui.PushStyleVar(StyleVar.WindowPadding, Vector2.Zero);
        // No frame, no mouse or keyboard, no saved place, no background.
        var open = Ui.Begin("###" + name, (WindowFlags)0x313AB);
        Ui.PopStyleVar(1);
        return open;
    }

    public static void End() => Ui.End();

    private static void ReadAspect()
    {
        try
        {
            var exe = Environment.ProcessPath;
            var root = Path.GetDirectoryName(Path.GetDirectoryName(exe));
            if (root == null) return;
            var file = Path.Combine(root, "Settings", exe!.Contains("PTR", StringComparison.OrdinalIgnoreCase) ? "PTR" : "Public", "settings.xml");
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            _aspect = XDocument.Load(stream).Root?.Element("aspect_mode")?.Value.Trim().ToLowerInvariant() == "stretch" ? 2 : 0;
        }
        catch (Exception) { }                    // the usual shape is the best guess
    }

    private static void View(out Vector2 corner, out float width, out float height)
    {
        (width, height) = (_size.X, _size.Y);
        if (_wide || _aspect != 2)
        {
            var shape = _wide ? 16 / 9f : 4 / 3f;
            if (width / height > shape) width = height * shape; else height = width / shape;
        }
        corner = new((_size.X - width) / 2, (_size.Y - height) / 2);
    }

    /// <summary>A place on the menu canvas, in pixels.</summary>
    public static Vector2 At(float x, float y)
    {
        View(out var corner, out var width, out var height);
        x = 256 + (x - 256) * _menu;
        y = 224 + (y - 224) * _menu;
        return new(MathF.Round(corner.X + width * (0.5f + (_wide ? 0.75f : 1) * (x / 512 - 0.5f))), MathF.Round(corner.Y + height * y / 448));
    }

    /// <summary>A panel: the frame around a list or a page.</summary>
    public static void Panel(Vector2 p, float w, float h, float a, float fill = 0.9f) => Box(p, w, h, a, fill, MathF.Min(11 * S, h / 2));

    /// <summary>A row or a one-line bar; picked gives it the gold edge.</summary>
    public static void Bar(Vector2 p, float w, float h, float a, bool picked = false)
    {
        Box(p, w, h, picked ? a : a * 0.75f, 0.9f, h / 2);
        if (!picked) return;
        var line = MathF.Max(1, 1.4f * S);
        if (_classic) Draw.Rect(p, p + new Vector2(w, h), A(_pick, a), h / 2, line, foreground: Over);
        else Draw.Polyline(Corners(p, p + new Vector2(w, h)), A(_pick, a), line, true, foreground: Over);
    }

    private static void Box(Vector2 p, float w, float h, float a, float fill, float round)
    {
        var q = p + new Vector2(w, h);
        var line = MathF.Max(1, S);
        if (_classic)
        {
            Draw.RectFilled(p, q, A(_fill, a * fill), round, foreground: Over);
            Draw.RectFilled(p + new Vector2(round / 2, 2 * S), new(q.X - round / 2, p.Y + round), A(_shine, a * 0.55f), round / 2, foreground: Over);
            Draw.Rect(p, q, A(_rim, a * 0.8f), round, line, foreground: Over);
            return;
        }
        var c = MathF.Min(10 * S, h / 2);
        var shape = Corners(p, q);
        Draw.Polygon(shape, A(_fill, a * fill), foreground: Over);
        var (lit, none) = (A(_shine, a * 0.5f), A(_shine, 0));
        var (left, middle, right) = (p.X + c, p.X + w * 0.36f, p.X + w * 0.72f);
        Draw.Gradient(new(left, p.Y + 1), new(middle, q.Y - 1), none, lit, lit, none, foreground: Over);
        Draw.Gradient(new(middle, p.Y + 1), new(right, q.Y - 1), lit, none, none, lit, foreground: Over);
        Draw.Polyline(shape, A(_rim, a * 0.85f), line, true, foreground: Over);
    }

    // The Plate look: a box with its corners cut off
    private static ReadOnlySpan<Vector2> Corners(Vector2 p, Vector2 q)
    {
        var c = MathF.Min(10 * S, (q.Y - p.Y) / 2);
        Shape[0] = new(p.X + c, p.Y);
        Shape[1] = new(q.X - c, p.Y);
        Shape[2] = new(q.X, p.Y + c);
        Shape[3] = new(q.X, q.Y - c);
        Shape[4] = new(q.X - c, q.Y);
        Shape[5] = new(p.X + c, q.Y);
        Shape[6] = new(p.X, q.Y - c);
        Shape[7] = new(p.X, p.Y + c);
        return Shape;
    }

    /// <summary>A small label that sits on the upper edge of a panel or list.</summary>
    public static float Label(Vector2 p, string text, float a)
    {
        var (w, h) = (Width(text, 15 * S) + 24 * S, 20 * S);
        if (_classic) Draw.RectFilled(p, p + new Vector2(w, h), A(_fill, a), h / 2, foreground: Over);
        else Draw.Polygon(Corners(p, p + new Vector2(w, h)), A(_fill, a), foreground: Over);
        Bar(p, w, h, a);
        Text(p.X + 12 * S, p.Y + h / 2, text, White, a, w);
        return w;
    }

    /// <summary>The arrow in front of the picked row.</summary>
    public static void Cursor(float x, float y, float a)
    {
        Wedge[0] = new(x - 10 * S, y - 6 * S);
        Wedge[1] = new(x, y);
        Wedge[2] = new(x - 10 * S, y + 6 * S);
        Draw.Polygon(Wedge, A(White, a), foreground: Over);
        Draw.Polyline(Wedge, A(Ink, a * 0.9f), MathF.Max(1, S), true, foreground: Over);
    }

    /// <summary>
    /// A page that was laid out for the game's own window (39 to 473, rows of 16 between its edges): its texts keep their places.
    /// Texts at x 67 that are not notes are rows to pick from when rowsToPick is set, and ">" marks the picked one.
    /// </summary>
    public static void Page(string title, float y, int rows, IEnumerable<(float X, float Y, uint Color, string Text)> lines, bool rowsToPick)
    {
        const float left = 39, right = 473, middle = 8;             // a text's place is its top, and it is 16 high
        const uint Note = 0x808050;
        var all = lines.ToList();
        var corner = At(left, y);
        var end = At(right, y + 32 + 16 * rows);
        Panel(corner, end.X - corner.X, end.Y - corner.Y, 1, 0.95f);
        if (title != "") Label(corner + new Vector2(14 * S, -10 * S), title, 1);
        var height = 21 * S;
        if (rowsToPick)
            foreach (var line in all.Where(l => l.X == 67 && l.Color != Note))
            {
                var (from, to) = (At(59, line.Y + middle), At(right - 12, line.Y + middle));
                var picked = all.Any(l => l.Text == ">" && l.Y == line.Y);
                Bar(new(from.X, MathF.Round(from.Y - height / 2)), to.X - from.X, height, picked ? 1 : 0.55f, picked);
                if (picked) Cursor(from.X - 3 * S, from.Y, 1);
            }
        foreach (var line in all)
        {
            if (line.Text == ">") continue;
            // A text ends where the next one in its row starts
            var next = all.Where(l => l.Y == line.Y && l.X > line.X).Select(l => l.X).DefaultIfEmpty(right - 10).Min();
            var at = At(line.X, line.Y + middle);
            // The picked row has its gold edge, so its texts stay white
            var colour = rowsToPick && all.Any(l => l.Text == ">" && l.Y == line.Y) ? White : From(line.Color);
            Text(at.X, at.Y, line.Text, colour, 1, At(next, 0).X - at.X - 4 * S);
        }
    }

    // The game's text colours (0xBBGGRR, 80h = full) as Custom HUD has them
    private static Vector4 From(uint c) => c switch
    {
        0x808080 => White,
        0x20A0A0 => Gold,
        _ => new(MathF.Min(1, (c & 255) / 128f), MathF.Min(1, (c >> 8 & 255) / 128f), MathF.Min(1, (c >> 16 & 255) / 128f), 1),
    };

    /// <summary>How wide a text is at this size in pixels.</summary>
    public static float Width(string text, float size)
    {
        Ui.PushFont(Font.Display, size);
        var r = Ui.CalcTextSize(text);
        Ui.PopFont();
        return r.Y > 0 ? r.X * size / r.Y : r.X;
    }

    /// <summary>A text with a dark edge, its middle at y; made smaller where it is wider than room. align: -1 left, 0 middle, 1 right.</summary>
    public static void Text(float x, float y, string text, Vector4 colour, float a, float room, int align = -1, float size = 15)
    {
        size *= S;
        var width = Width(text, size);
        if (width > room) (size, width) = (MathF.Max(size * room / width, size * 0.6f), MathF.Min(room, width));
        var at = new Vector2(MathF.Round(align < 0 ? x : align == 0 ? x - width / 2 : x - width), MathF.Round(y - size * 0.62f));
        var edge = MathF.Max(1, MathF.Round(size / 16));
        for (var i = -1; i <= 1; i++)
            for (var j = -1; j <= 1; j++)
                if (i != 0 || j != 0) Draw.Text(at + new Vector2(i, j) * edge, A(Ink, a), text, Font.Display, size, foreground: Over);
        Draw.Text(at, A(colour, a), text, Font.Display, size, foreground: Over);
    }

    /// <summary>One line of text whose first letters have another colour.</summary>
    public static void Text(float x, float y, string text, int letters, Vector4 first, Vector4 colour, float a, float room, float size = 15)
    {
        var all = Width(text, size * S);
        if (all > room) size *= MathF.Max(room / all, 0.6f);
        var w = Width(text[..letters], size * S);
        if (letters > 0) Text(x, y, text[..letters], first, a, room, size: size);
        if (letters < text.Length) Text(x + w, y, text[letters..], colour, a, MathF.Max(1, room - w), size: size);
    }

    private static Vector4 Rgb(int c) => new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, 1);
    private static Vector4 A(Vector4 c, float a) => c with { W = Math.Clamp(a, 0, 1) };
    private static Vector4 Solid(Vector4 c) => c with { W = 1 };

    // The accent's hue, as bright as the colour was
    private static Vector4 Tint(Vector4 c, Vector4 accent)
    {
        static float Light(Vector4 v) => 0.2126f * v.X + 0.7152f * v.Y + 0.0722f * v.Z;
        var grey = MathF.Min(accent.X, MathF.Min(accent.Y, accent.Z));
        var pure = accent - new Vector4(grey, grey, grey, 0) * 0.5f;
        var r = Light(pure) > 0.0001f ? pure * (Light(c) / Light(pure)) : c;
        return Solid(Vector4.Clamp(r, Vector4.Zero, Vector4.One));
    }
}
