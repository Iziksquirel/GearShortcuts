namespace GearShortcuts;

public enum What { Set = 1, Clear = 2, Square = 3 }

/// <summary>Something that the player did in the Shortcuts menu.</summary>
public readonly record struct Event(What What, int Button, Shortcut Shortcut);

/// <summary>How things stand in the game. Without Ready only the player is sure.</summary>
public sealed record Look(Guid Player, bool Ready, int[] Gear, bool Popup, int Button, Shortcut[] Buttons);

/// <summary>What a button should hold with a piece of gear at a place.</summary>
public readonly record struct Wanted(int Part, int Gear, int Button, Shortcut Holds);

/// <summary>Decides what each gear specific button should hold. It never uses one.</summary>
public sealed class Engine(string folder)
{
    // The list of gear can lack a piece for a moment, but never has a wrong one: only an empty place has to last to count.
    public const double SettleEmpty = 1.0;

    private readonly int[] _worn = new int[Gear.Parts], _next = new int[Gear.Parts];
    private readonly bool[] _known = new bool[Gear.Parts];
    private readonly double[] _since = new double[Gear.Parts];
    private readonly Dictionary<(int Button, int Part), Rule> _passed = new();
    private Shortcut[]? _last;
    private bool _unsaved;
    private int _weapon;

    public Book? Book { get; private set; }

    /// <summary>What Want gives has changed.</summary>
    public bool Changed { get; set; }

    /// <summary>The player just switched to another weapon; set to false by who has shown it.</summary>
    public bool Switched { get; set; }

    /// <summary>The piece worn at a place, or null while that is not sure.</summary>
    public int? Worn(int part) => _known[part] ? _worn[part] : null;

    public void Seen(Look look, double now)
    {
        if (!look.Ready)
        {
            for (var p = 0; p < Gear.Parts; p++) _since[p] = now;
            return;
        }
        if (Book?.Player != look.Player)
        {
            Flush();
            Book = new(folder, look.Player);
            Array.Clear(_known);
            (_weapon, Switched) = (0, false);
            Array.Fill(_next, -1);
            _passed.Clear();
            _last = null;
            Changed = true;
        }
        if (look.Gear[0] != 0 && look.Gear[0] != _weapon)
        {
            if (_weapon != 0) Switched = true;
            _weapon = look.Gear[0];
        }
        for (var p = 0; p < Gear.Parts; p++)
        {
            var gear = look.Gear[p];
            if (_next[p] != gear)
            {
                _next[p] = gear;
                _since[p] = now;
            }
            if ((_known[p] && _worn[p] == gear) || (gear == 0 && now - _since[p] < SettleEmpty)) continue;
            if (_known[p]) Keep(p);
            _worn[p] = gear;
            _known[p] = Changed = true;
        }
        if (look.Buttons.Any(b => !b.Empty)) _last = look.Buttons;
        if (look.Popup) return;
        _passed.Clear();
        Flush();
    }

    /// <summary>Another piece is put on: a button that was never set since it follows this place keeps, for the old one, what it held.</summary>
    private void Keep(int part)
    {
        if (_last == null) return;
        foreach (var (button, rule) in Book!.Rules)
            {
                if (rule.Part != part || rule.With.Count > 0 || _last[button].Empty) continue;
                rule.With[_worn[part]] = _last[button];
                _unsaved = true;
            }
    }

    public void Did(Event e)
    {
        if (Book == null || e.Button is < 0 or >= Book.Buttons) return;
        Changed = _unsaved = true;
        switch (e.What)
        {
            case What.Set:
                if (Book.Rules.TryGetValue(e.Button, out var rule) && _known[rule.Part]) rule.With[_worn[rule.Part]] = e.Shortcut;
                break;
            case What.Clear:
                for (var i = 0; i < 32; i++) Book.Rules.Remove(e.Button + i);
                break;
            case What.Square:
                var part = 0;
                if (Book.Rules.Remove(e.Button, out var old))
                {
                    _passed[(e.Button, old.Part)] = old;             // comes back when the player goes round, while the popup is open
                    part = old.Part + 1;
                }
                if (part < Gear.Parts) Book.Rules[e.Button] = _passed.GetValueOrDefault((e.Button, part)) ?? new Rule(part);
                break;
        }
    }

    private static string More(int count) => $" and {count} more";

    public void Remove(int button)
    {
        if (Book?.Rules.Remove(button) == true) Changed = _unsaved = true;
    }

    public void Flush()
    {
        if (_unsaved) Book?.Save();
        _unsaved = false;
    }

    /// <summary>What the buttons should hold with each piece of gear. With an empty place only while it is sure to be empty.</summary>
    public List<Wanted> Want() => Book == null ? [] :
        (from r in Book.Rules
         from w in r.Value.With
         where w.Key != 0 || Worn(r.Value.Part) == 0
         select new Wanted(r.Value.Part, w.Key, r.Key, w.Value)).ToList();

    /// <summary>The two lines above the popup for a button.</summary>
    /// <summary>How many letters at the start of the last line from <see cref="Lines"/> belong to the worn gear; 0 if none do.</summary>
    public int Mark { get; private set; }

    public (string Top, string Bottom) Lines(int button)
    {
        Mark = 0;
        if (Book == null || !Book.Rules.TryGetValue(button, out var rule)) return ("Square: change this button with your weapon", "Now it stays the same with all gear.");
        var next = rule.Part + 1 < Gear.Parts ? Gear.Part(rule.Part + 1) : "off";
        var with = rule.With.Reverse().Select(w => (Gear: w.Key, w.Value.Name)).ToList();
        if (_known[rule.Part])
        {
            var i = with.FindIndex(w => w.Gear == _worn[rule.Part]);
            var now = i >= 0 ? with[i] : (_worn[rule.Part], _last?[button].Name ?? "nothing");
            if (i >= 0) with.RemoveAt(i);
            with.Insert(0, now);
        }
        var (bottom, first) = ("", 0);
        for (var i = 0; i < with.Count; i++)
        {
            var add = (i > 0 ? ", " : "") + $"{Gear.Name(with[i].Gear)}: {with[i].Name}";
            var rest = i + 1 < with.Count ? More(with.Count - i - 1) : "";
            if (bottom.Length + add.Length + rest.Length > Page.Width)
            {
                if (i > 0) bottom += More(with.Count - i);
                else bottom = add[..(first = Math.Min(add.Length, Page.Width - rest.Length))] + rest;
                break;
            }
            bottom += add;
            if (i == 0) first = bottom.Length;
        }
        if (_known[rule.Part]) Mark = first;
        return ($"Changes with: {Gear.Part(rule.Part)}".PadRight(28) + $"Square: {next}", bottom);
    }
}

/// <summary>The box: two lines of up to 56 letters, 7 pixels each, above the game's own windows.</summary>
public static class Page
{
    /// <summary>The box's texts: x, y, colour and words. The first letters of the last line, for the worn gear, are green.</summary>
    public static List<(float X, float Y, uint Colour, string Text)> Texts(string top, string bottom, int mark)
    {
        var texts = new List<(float, float, uint, string)> { (X, Y + First, Yellow, top) };
        if (mark > 0) texts.Add((X, Y + First + Next, Green, bottom[..mark]));
        if (mark < bottom.Length) texts.Add((X + Letter * mark, Y + First + Next, White, bottom[mark..]));
        return texts;
    }

    public const int Width = 56, Rows = 2;
    public const float X = 57, Y = 0, First = 13, Next = 20, Letter = 7;
    public const uint White = 0x808080, Yellow = 0x20A0A0, Green = 0x40A040;           // 0xBBGGRR
}
