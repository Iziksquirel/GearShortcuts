using System.Numerics;

namespace GearShortcuts;

/// <summary>Reads game memory at an address into a buffer; returns the bytes read.</summary>
public delegate int ReadMemory(nint address, Span<byte> into);

/// <summary>
/// Finds the hands that hold the player's weapon on the screen, only by reading: the character's place, the camera, and the
/// character's model, in which the game keeps where all its parts are and what is held where. Everything read is checked, so with
/// anything unexpected there is no hand. For client 0.1.825a.
/// </summary>
public sealed class Hands(ReadMemory read)
{
    // From the game's menu object: in a town, and in a field or dungeon, whose object starts 80h earlier.
    private static readonly (int Place, int Turn, int Camera, int Model)[] Scenes = [(0x6878, 0x6890, 0x7A90, 0x5760), (0xADF0, 0xAE08, 0xB554, 0x6E10)];
    private const int Town = 0x7D08, Shape = 0x5379;
    // In the model: the list of parts as last drawn (capacity, pointer, count), and the list of what is held
    private const int Parts = 0xC8, PartSize = 0x50, PartNumber = 0x44, PartPlace = 0x30, MostParts = 400;
    private const int Held = 0x130, HeldSize = 0x10, HeldBy = 8, MostHeld = 4;
    private const float Middle = 90;                                 // about how high the hands are when the model did not tell

    private readonly float[] _view = new float[16], _clip = new float[16];
    private Vector3 _place;
    private float _turn;

    /// <summary>Where the hands with a weapon are in the world: one, or two for twin blades; none when that could not be read.</summary>
    public List<Vector3> Places { get; } = new();

    /// <summary>What was found, for the log.</summary>
    public string Note { get; private set; } = "";

    /// <summary>The game's screen is wide.</summary>
    public bool Wide { get; private set; }

    /// <summary>Reads everything; false when the player or the camera cannot be made out.</summary>
    public bool Update(nint menu)
    {
        Places.Clear();
        if (menu == 0) return false;
        Span<byte> two = stackalloc byte[2];
        Wide = read(menu + Shape, two[..1]) == 1 && two[0] != 0;
        var town = read(menu + Town, two) == 2 && BitConverter.ToUInt16(two) is >= 1 and <= 6;
        return (town && See(menu, Scenes[0])) || See(menu, Scenes[1]);
    }

    private bool See(nint menu, (int Place, int Turn, int Camera, int Model) scene)
    {
        Span<byte> b = stackalloc byte[0x80];
        if (read(menu + scene.Camera, b) != b.Length) return false;
        for (var i = 0; i < 16; i++) (_view[i], _clip[i]) = (BitConverter.ToSingle(b[(i * 4)..]), BitConverter.ToSingle(b[(0x40 + i * 4)..]));
        if (!Fits() || read(menu + scene.Place, b[..12]) != 12) return false;
        _place = new(BitConverter.ToSingle(b), BitConverter.ToSingle(b[4..]), BitConverter.ToSingle(b[8..]));
        if (read(menu + scene.Turn, b[..4]) != 4) return false;
        _turn = BitConverter.ToSingle(b);
        if (!float.IsFinite(_place.LengthSquared()) || !float.IsFinite(_turn) || MathF.Abs(_turn) > 100) return false;
        Find(menu + scene.Model);
        return true;
    }

    private void Find(nint model)
    {
        var (capacity, parts, count) = (Number(model + Parts), Number(model + Parts + 8), Number(model + Parts + 16));
        var (held, holds) = (Number(model + Held), Number(model + Held + 8));
        Note = $"{count} parts, {holds} held";
        if (capacity < count || count is < 1 or > MostParts || holds is < 1 or > MostHeld || !Address(parts) || !Address(held)) return;
        var list = new byte[holds * HeldSize];
        var all = new byte[count * PartSize];
        if (read((nint)held, list) != list.Length || read((nint)parts, all) != all.Length) { Note += ", not readable"; return; }
        for (var h = 0; h < holds; h++)
            for (var at = 0; at < all.Length; at += PartSize)
            {
                if (BitConverter.ToInt32(all, at + PartNumber) != BitConverter.ToInt32(list, h * HeldSize + HeldBy)) continue;
                var p = new Vector3(BitConverter.ToSingle(all, at + PartPlace), BitConverter.ToSingle(all, at + PartPlace + 4), BitConverter.ToSingle(all, at + PartPlace + 8));
                if (p.Length() < 300) Places.Add(_place + Turned(p));     // also false for anything that is not a number
                break;
            }
        Note += $", {Places.Count} found";
    }

    private long Number(nint at)
    {
        Span<byte> b = stackalloc byte[8];
        return read(at, b) == 8 ? BitConverter.ToInt64(b) : -1;
    }

    private static bool Address(long a) => a is > 0xFFFF and < 0x7FFF_FFFF_0000;

    /// <summary>The middle of the character.</summary>
    public Vector3 Guess() => _place + new Vector3(0, 0, Middle);

    private Vector3 Turned(Vector3 p)
    {
        var (sin, cos) = MathF.SinCos(_turn);
        return new(cos * p.X - sin * p.Y, sin * p.X + cos * p.Y, p.Z);
    }

    // The two matrices have to belong together: the view's axes are as long as they should be, and its depth is the other's w.
    private bool Fits()
    {
        for (var i = 0; i < 16; i++)
            if (!float.IsFinite(_view[i]) || !float.IsFinite(_clip[i])) return false;
        for (var r = 0; r < 4; r++)
            if (MathF.Abs(_view[r * 4 + 2] - _clip[r * 4 + 3]) > 0.001f * MathF.Max(1, MathF.Abs(_view[r * 4 + 2]))) return false;
        for (var r = 0; r < 3; r++)
            if (new Vector3(_view[r * 4], _view[r * 4 + 1], _view[r * 4 + 2]).LengthSquared() is < 0.95f or > 1.05f) return false;
        return true;
    }

    /// <summary>Where a point is on the game's 512 x 448 canvas and how large one unit of the world is there, or null when it cannot be seen.</summary>
    public (Vector2 At, float Unit)? OnCanvas(Vector3 p)
    {
        if (Project(p) is not { } at || at.X is < -20 or > 532 || at.Y is < -20 or > 468) return null;
        return Project(p + Vector3.UnitZ * 20) is { } up ? (at, Vector2.Distance(at, up) / 20) : null;
    }

    private Vector2? Project(Vector3 p)
    {
        double Row(int c) => (double)p.X * _clip[c] + (double)p.Y * _clip[4 + c] + (double)p.Z * _clip[8 + c] + _clip[12 + c];
        var w = Row(3);
        // The game's picture is centred on 2048, and it takes 1792 and 1824 off when it draws.
        return w > 1 ? new((float)(Row(0) / w - 1792), (float)(Row(1) / w - 1824)) : null;
    }
}
