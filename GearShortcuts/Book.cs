using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace GearShortcuts;

/// <summary>What a shortcut button holds: the game's own 22 bytes. The first says what kind it is, 0 for nothing.</summary>
public sealed class Shortcut : IEquatable<Shortcut>
{
    public const int Size = 22;
    private readonly byte[] _data = new byte[Size];

    public Shortcut(ReadOnlySpan<byte> data)
    {
        if (data[0] != 0) data[..Size].CopyTo(_data);                // an empty one has leftovers behind the 0
    }

    public ReadOnlySpan<byte> Data => _data;
    public bool Empty => _data[0] == 0;

    public string Name => _data[0] switch
    {
        0 => "nothing",
        1 => "\"" + Encoding.UTF8.GetString(_data.AsSpan(1)).Split('\0')[0] + "\"",
        2 or 4 => Names.Skill(BitConverter.ToUInt16(_data, 2)),
        _ => Names.Item(_data[4], BitConverter.ToUInt16(_data, 2)),
    };

    public bool Equals(Shortcut? other) => other != null && _data.AsSpan().SequenceEqual(other._data);
    public override bool Equals(object? obj) => Equals(obj as Shortcut);
    public override int GetHashCode() => BitConverter.ToInt32(_data);
}

/// <summary>The five places for gear, and a worn piece as the addon's code notes it: 0 for none, else 0x1000000 + category * 0x10000 + number.</summary>
public static class Gear
{
    public const int Parts = 5;
    private static readonly string[] Labels = ["Weapon", "Head", "Body", "Hands", "Feet"];

    public static string Part(int part) => Labels[part];
    public static int PartOf(int gear) => Math.Max(0, (gear >> 16 & 0xFF) - 5);
    public static bool Known(int gear) => gear == 0 || (gear >> 24 == 1 && (gear >> 16 & 0xFF) <= 9);
    public static string Name(int gear) => gear == 0 ? "None" : Names.Item(gear >> 16 & 0xFF, gear & 0xFFFF);
}

/// <summary>A button that changes with one place for gear, and what it holds with each piece that was worn there.</summary>
public sealed class Rule(int part)
{
    public int Part { get; } = part;
    public Dictionary<int, Shortcut> With { get; } = new();
}

/// <summary>One character's gear specific buttons, kept in a file on this PC.</summary>
public sealed class Book
{
    public const int Buttons = 96;

    // The file. The names are only there to make it readable.
    private sealed class SavedRule
    {
        public int Button { get; set; }
        public string ButtonName { get; set; } = "";
        public int Part { get; set; }
        public string PartName { get; set; } = "";
        public List<SavedShortcut> With { get; set; } = [];
    }

    private sealed class SavedShortcut
    {
        public int Gear { get; set; }
        public string GearName { get; set; } = "";
        public string Shortcut { get; set; } = "";
        public string ShortcutName { get; set; } = "";
    }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly string _file;

    public Guid Player { get; }
    public SortedDictionary<int, Rule> Rules { get; } = new();

    /// <summary>What went wrong with the file, for the player; null when all is well.</summary>
    public string? Problem { get; private set; }

    public Book(string folder, Guid player)
    {
        Player = player;
        _file = Path.Combine(folder, $"shortcuts-{player:N}.json");
        if (!File.Exists(_file)) return;
        try
        {
            foreach (var r in JsonSerializer.Deserialize<List<SavedRule>>(File.ReadAllText(_file)) ?? [])
            {
                if (r is not { Button: >= 0 and < Buttons, Part: >= 0 and < Gear.Parts }) continue;
                var rule = new Rule(r.Part);
                foreach (var w in r.With ?? [])
                {
                    if (w?.Shortcut is not { Length: Shortcut.Size * 2 } hex || !Gear.Known(w.Gear)) continue;
                    try { rule.With[w.Gear] = new(Convert.FromHexString(hex)); } catch (FormatException) { }
                }
                Rules[r.Button] = rule;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            Problem = "Your gear specific shortcuts could not be read: " + e.Message;
            try { File.Copy(_file, _file + ".unreadable", true); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
        }
    }

    public void Save()
    {
        var all = Rules.Select(r => new SavedRule
        {
            Button = r.Key, ButtonName = ButtonName(r.Key), Part = r.Value.Part, PartName = Gear.Part(r.Value.Part),
            With = r.Value.With.Select(w => new SavedShortcut
            {
                Gear = w.Key, GearName = Gear.Name(w.Key), Shortcut = Convert.ToHexString(w.Value.Data), ShortcutName = w.Value.Name,
            }).ToList(),
        }).ToList();
        try
        {
            File.WriteAllText(_file + ".new", JsonSerializer.Serialize(all, Json));
            File.Move(_file + ".new", _file, true);
            Problem = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Problem = "Your gear specific shortcuts could not be saved: " + e.Message;
        }
    }

    /// <summary>Three sets, each with an alternate, of four shoulder buttons times four others.</summary>
    public static string ButtonName(int button)
    {
        string[] shoulders = ["L1", "R1", "L2", "R2"], others = ["Circle", "Triangle", "Square", "Cross"];
        return $"Set {button / 32 + 1}{(button % 32 >= 16 ? " Alternate" : "")}, {shoulders[button / 4 % 4]} + {others[button % 4]}";
    }
}
