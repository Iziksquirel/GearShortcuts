using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using ChaosGate;

namespace GearShortcuts;

/// <summary>
/// Everything that touches the game: the shortcut list, the Square button in the Shortcuts menu, and the box there. The code is in
/// dev/shortcuts.asm. It is only put in when all the game code that it relies on looks exactly as in client 0.1.825a; in any
/// other version the plugin does nothing. Nothing is sent to the server, and no shortcut is ever used by the plugin.
/// </summary>
internal sealed unsafe class Shortcuts : IDisposable
{
    private const string MenusSig = "55 41 57 41 56 41 55 41 54 56 57 53 48 81 EC 28 07 00 00 48 8D AC 24 80 00 00 00 44 0F 29 BD 90 06 00 00";
    private const long MenusAt = 0x1406CE140;        // where that is in 0.1.825a; the other addresses below are too
    private const string NotesKey = "ChaosGate.GearShortcuts.Notes";

    // The notes, as in dev/shortcuts.asm
    private const int WantNote = 0, PageNote = 8, On = 0x10, New = 0x14, Beat = 0x18, Events = 0x1C, Queue = 0x20, Seen = 0x220, Like = 0xA90, Drawn = 0xA94, Alphas = 0xA98, Menu = 0xAA8, NotesSize = 0xB00;

    // The table at the end of the blocks: 0 = the notes, else a game address
    private static readonly long[] Table =
    [
        0, 0x1406B79E0, 0x140C30D30, 0x141545990, 0x141545998, 0x140716570, 0x1407DE920, 0x140761680, 0x14062C350, 0x1407FAAE0,
        0x1406B901F, 0x1407103FA, 0x140710500, 0x14071412B, 0x140714451, 0x140713A00, 0x1406CE1DF, 0x1406C3DFF,
    ];

    // Which block goes where, in the order they are put in
    private static readonly (int Block, long At)[] Places = [(0, 0x1406B9019), (1, 0x1407103F2), (2, 0x140714121), (4, 0x1406CE1D8), (5, 0x1406C3DF8), (3, 0x1407139F9), (6, 0x1407125E1)];
    private const int Palette = 6;                   // the green names on the game screen: left out if they can't be had

    private readonly List<CodePatch> _patches = new();
    private readonly Queue<nint> _old = new();
    private byte* _notes;
    private int _events, _beat;
    private double _beatAt;

    public bool Added { get; private set; }

    /// <summary>Puts the blocks in; returns what happened, for the log.</summary>
    public string Add(GameMemory mem)
    {
        var menus = mem.Resolve("gearshortcuts.menus", MenusSig);
        if (menus == 0) return "not found";
        int? Different((int At, byte[] Code)[] places)
        {
            foreach (var (at, code) in places)
            {
                var now = new byte[code.Length];
                if (mem.ReadBytes(menus + at, now) != now.Length || !now.AsSpan().SequenceEqual(code)) return at;
            }
            return null;
        }
        if (Different(ShortcutCode.Expected) is { } wrong) return $"different at {wrong:X}";
        var palette = Different(ShortcutCode.Palette) == null;
        nint Real(long address) => (nint)(menus + (address - MenusAt));

        // The notes outlive the plugin, as the blocks do, since the game may still be in a block when the plugin is turned off.
        if (!nint.TryParse(Environment.GetEnvironmentVariable(NotesKey), out var notes) || notes == 0)
        {
            notes = (nint)NativeMemory.AllocZeroed(NotesSize);
            Environment.SetEnvironmentVariable(NotesKey, notes.ToString());
        }
        _notes = (byte*)notes;
        SetPointer(WantNote, 0);
        SetPointer(PageNote, 0);
        _events = Get(Events);
        Set(New, 0);
        Set(Like, 0);
        SetPointer(Menu, 0);
        Set(Drawn, Get(Beat) - 2);

        var blocks = (byte[])ShortcutCode.Code.Clone();
        int Offset(int i) => BinaryPrimitives.ReadInt32LittleEndian(blocks.AsSpan(i * 4));
        for (var i = 0; i < Table.Length; i++)
            BinaryPrimitives.WriteInt64LittleEndian(blocks.AsSpan(Offset(Places.Length) + i * 8), Table[i] == 0 ? notes : Real(Table[i]));
        var cave = mem.WriteCodeCave("gear-shortcuts", blocks.Length, _ => blocks);
        if (cave == 0) return "no room for the code";

        foreach (var (block, where) in Places)
        {
            if (block == Palette && !palette) continue;
            var at = Real(where);
            var old = new byte[5];
            if (mem.ReadBytes(at, old) != 5) { Dispose(); return "not readable"; }
            var jump = new byte[5];
            jump[0] = (byte)(block == Palette ? 0xE8 : 0xE9);   // a call stays a call
            BinaryPrimitives.WriteInt32LittleEndian(jump.AsSpan(1), (int)(cave + Offset(block) - (at + 5)));
            var patch = mem.PatchCode(at, old, jump);
            if (patch == null && block == Palette) { palette = false; continue; }
            if (patch == null) { Dispose(); return $"not changed at {where:X}"; }
            _patches.Add(patch);
        }
        Added = true;
        Set(On, 1);
        return palette ? "added" : "added, without the green names on the game screen";
    }

    /// <summary>Custom HUD can be matched: where it draws the Shortcuts page, the box is left to the plugin.</summary>
    public void Match(bool on) => Set(Like, on ? 1 : 0);

    /// <summary>The plugin should draw the box now: how visible its frame and texts are (0 to 1), the menu scale, and if the screen is wide.</summary>
    public (float Frame, float Text, float Scale, bool Wide)? Box(double now)
    {
        if (!Running(now) || _beat - Get(Drawn) is < 0 or > 1) return null;
        static float Part(int a) => Math.Clamp(a, 0, 0x80) / 128f;
        var frame = Part(Get(Alphas));
        return (frame, Math.Min(frame, Part(Get(Alphas + 4))), BitConverter.Int32BitsToSingle(Get(Alphas + 8)), Get(Alphas + 12) != 0);
    }

    /// <summary>The game's menu object, or 0 while the game has no frames with a character.</summary>
    public nint MenuNow(double now) => Running(now) ? *(nint*)(_notes + Menu) : 0;

    private bool Running(double now)
    {
        var beat = Get(Beat);
        if (beat != _beat) (_beat, _beatAt) = (beat, now);
        return now - _beatAt <= 0.3;
    }

    private int Get(int note) => Volatile.Read(ref *(int*)(_notes + note));
    private void Set(int note, int value) => Volatile.Write(ref *(int*)(_notes + note), value);
    private void SetPointer(int note, nint value) => Volatile.Write(ref *(nint*)(_notes + note), value);

    /// <summary>Puts something else in, and gives back what has not been used for a while.</summary>
    private void Replace(int note, nint value)
    {
        var old = *(nint*)(_notes + note);
        SetPointer(note, value);
        if (old != 0) _old.Enqueue(old);
        while (_old.Count > 16) NativeMemory.Free((void*)_old.Dequeue());
    }

    /// <summary>What the player did since the last call.</summary>
    public List<Event> TakeEvents()
    {
        var r = new List<Event>();
        var count = Get(Events);
        if (count - _events > 16) _events = count - 16;
        for (; _events != count; _events++)
        {
            var e = _notes + Queue + (_events & 15) * 0x20;
            r.Add(new((What)(*(int*)e), *(int*)(e + 4), new(new ReadOnlySpan<byte>(e + 8, Shortcut.Size))));
        }
        return r;
    }

    /// <summary>How things stand, or null when the game had no new frame.</summary>
    public Look? TakeLook()
    {
        if (Get(New) == 0) return null;
        var s = _notes + Seen;
        var gear = new int[Gear.Parts];
        for (var i = 0; i < gear.Length; i++) gear[i] = *(int*)(s + 0x10 + 4 * i);
        var ready = *(int*)(s + 0x24) == 1;
        var buttons = new Shortcut[ready ? Book.Buttons : 0];
        for (var i = 0; i < buttons.Length; i++) buttons[i] = new(new ReadOnlySpan<byte>(s + 0x30 + i * Shortcut.Size, Shortcut.Size));
        var look = new Look(new Guid(new ReadOnlySpan<byte>(s, 16)), ready, gear, *(int*)(s + 0x28) == 1, *(int*)(s + 0x2C), buttons);
        Set(New, 0);
        return look;
    }

    /// <summary>What the game's list should hold for this character with each piece of gear. The blocks pick the ones for the worn gear.</summary>
    public void Want(Guid player, IReadOnlyCollection<Wanted> all)
    {
        const int first = 0x20, size = 0x28;
        var memory = (byte*)NativeMemory.AllocZeroed((nuint)(first + all.Count * size));
        player.TryWriteBytes(new Span<byte>(memory, 16));
        *(int*)(memory + 0x10) = all.Count;
        var to = memory + first;
        foreach (var w in all)
        {
            *(int*)to = 1;
            *(int*)(to + 4) = w.Part;
            *(int*)(to + 8) = w.Gear;
            *(int*)(to + 12) = w.Button;
            w.Holds.Data.CopyTo(new Span<byte>(to + 16, Shortcut.Size));
            to += size;
        }
        Replace(WantNote, (nint)memory);
    }

    // Count, y, rows and button, then 24 bytes for each text: x, y, colour, length, pointer
    public void Show(int button, string top, string bottom, int mark)
    {
        var page = Page.Texts(top, bottom, mark);
        var texts = page.Select(t => Encoding.UTF8.GetBytes(t.Text)).ToArray();
        var memory = (byte*)NativeMemory.AllocZeroed((nuint)(16 + texts.Sum(t => 24 + t.Length)));
        var text = memory + 16 + 24 * texts.Length;
        for (var i = 0; i < texts.Length; i++)
        {
            var item = memory + 16 + 24 * i;
            texts[i].CopyTo(new Span<byte>(text, texts[i].Length));
            *(float*)item = page[i].X;
            *(float*)(item + 4) = page[i].Y;
            *(uint*)(item + 8) = page[i].Colour;
            *(int*)(item + 12) = texts[i].Length;
            *(nint*)(item + 16) = (nint)text;
            text += texts[i].Length;
        }
        *(int*)memory = texts.Length;
        *(float*)(memory + 4) = Page.Y;
        *(int*)(memory + 8) = Page.Rows;
        *(int*)(memory + 12) = button;
        Replace(PageNote, (nint)memory);
    }

    public void Dispose()
    {
        if (_notes != null) Set(On, 0);
        for (var i = _patches.Count - 1; i >= 0; i--) _patches[i].Dispose();
        _patches.Clear();
        Added = false;
        if (_notes == null) return;
        // What was shown and wanted last is not freed: a frame that is being worked on may still use it.
        SetPointer(PageNote, 0);
        SetPointer(WantNote, 0);
    }
}
