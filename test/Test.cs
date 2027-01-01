using System.Numerics;
using GearShortcuts;

// The part that decides what a button holds. Usage: dotnet run
var n = 0;
void Eq(object? a, object? b) { n++; if (!Equals(a, b)) throw new Exception($"check {n}: got {a}, expected {b}"); }
var folder = Directory.CreateTempSubdirectory().FullName;
var me = Guid.NewGuid();
Shortcut Skill(int id) { var d = new byte[22]; d[0] = 2; BitConverter.TryWriteBytes(d.AsSpan(2), (short)id); return new(d); }
Shortcut Item(byte c, byte i) { var d = new byte[22]; d[0] = 3; d[2] = i; d[4] = c; return new(d); }
Shortcut Say(string t) { var d = new byte[22]; d[0] = 1; System.Text.Encoding.UTF8.GetBytes(t).CopyTo(d, 1); return new(d); }
var none = new Shortcut(new byte[] { 0, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 });
const int hatchet = 0x1030000, sorcery = 0x103001E, bandana = 0x1060000, cap = 0x1060001;
Shortcut axel = Skill(96), ani = Skill(119);

// a small game: does with the list what the addon's code does
var list = new Shortcut[96];
int[] gear = [hatchet, bandana, 0, 0, 0];
double now = 0;
var popup = false;
var player = me;
var e = new Engine(folder);
void Frames(double s) { for (var t = 0.0; t < s; t += 0.05) { now += 0.05; foreach (var w in e.Want()) if (gear[w.Part] == w.Gear && e.Book!.Player == player) list[w.Button] = w.Holds; e.Seen(new(player, true, [.. gear], popup, 2, [.. list]), now); } }
void Put(int b, Shortcut s) { list[b] = s; e.Did(new(What.Set, b, s)); Frames(0.1); }
void Square(int b) { popup = true; Frames(0.1); e.Did(new(What.Square, b, none)); Frames(0.1); }
void Wear(int part, int g) { gear[part] = g; Frames(1.2); }
void Start() { Array.Fill(list, none); list[2] = axel; list[3] = Item(10, 0); }

Eq(axel.Name, "Axel Pain"); Eq(ani.Name, "Ani Basher"); Eq(Gear.Name(hatchet), "Hatchet"); Eq(Gear.Name(sorcery), "Sorcery's Axe"); Eq(Item(10, 0).Name, "Health Drink"); Eq(Say("Hi!").Name, "\"Hi!\""); Eq(none.Equals(new Shortcut(new byte[22])), true);
Eq(Book.ButtonName(0), "Set 1, L1 + Circle"); Eq(Book.ButtonName(95), "Set 3 Alternate, R2 + Cross");

// Izik's example: Hatchet has Axel Pain, the Sorcery's Axe gets Ani Basher
Start(); Frames(2); Eq(e.Lines(2).Top.StartsWith("Square:"), true);
Eq(e.Mark, 0); Square(2); Eq(e.Lines(2), ("Changes with: Weapon        Square: Head", "Hatchet: Axel Pain")); Eq(e.Mark, 18); { var t = Page.Texts("top", "Hatchet: Axel Pain, B: C", 18); Eq(t.Count, 3); Eq(t[1], (57f, 33f, Page.Green, "Hatchet: Axel Pain")); Eq(t[2], (57f + 7 * 18, 33f, Page.White, ", B: C")); Eq(Page.Texts("top", "abc", 0).Count, 2); Eq(Page.Texts("top", "abc", 3).Count, 2); } popup = false; Frames(0.1);
Wear(0, sorcery); Eq(list[2], axel); Eq(e.Lines(2).Bottom, "Sorcery's Axe: Axel Pain, Hatchet: Axel Pain"); Eq(e.Mark, "Sorcery's Axe: Axel Pain".Length);
Put(2, ani); Eq(list[2], ani); Wear(0, hatchet); Eq(list[2], axel); Wear(0, sorcery); Eq(list[2], ani); Eq(list[3].Name, "Health Drink");
Eq(e.Lines(2).Bottom, "Sorcery's Axe: Ani Basher, Hatchet: Axel Pain");
Wear(1, cap); Eq(list[2], ani);                                       // other places don't matter
gear[0] = hatchet; Frames(0.05); Eq(list[2], axel); gear[0] = sorcery; Frames(0.05); Eq(list[2], ani);      // at once
gear[0] = 0; Frames(0.5); Eq(e.Worn(0), sorcery); gear[0] = sorcery; Frames(0.3);
Wear(0, 0x103000B); Eq(list[2], ani); Eq(e.Lines(2).Bottom.StartsWith("Earth Axe: Ani Basher"), true); Wear(0, hatchet); Eq(list[2], axel);
Put(2, none); Wear(0, sorcery); Eq(list[2], ani); Wear(0, hatchet); Eq(list[2].Empty, true); Put(2, axel);
Put(3, ani); Wear(0, sorcery); Eq(list[3], ani);                                       // an ordinary button stays ordinary
list[2] = axel; Frames(0.1); Eq(list[2], ani);                                          // the game loaded its own file again
// after a restart
e = new Engine(folder); Start(); Frames(0.5); Eq(list[2], ani); Wear(0, hatchet); Eq(list[2], axel); Eq(e.Book!.Problem, null);
// another character
player = Guid.NewGuid(); Start(); list[2] = Skill(5); gear[0] = sorcery; Frames(2); Eq(list[2], Skill(5)); Eq(e.Book!.Rules.Count, 0);
player = me; Start(); Frames(2); Eq(list[2], ani);
// round all places and back: nothing lost; closing the popup makes it final
foreach (var p in new[] { "Head", "Body", "Hands", "Feet" }) { Square(2); Eq(e.Lines(2).Top.StartsWith("Changes with: " + p), true); }
Eq(e.Lines(2).Top.EndsWith("off"), true); Square(2); Eq(e.Lines(2).Top.StartsWith("Square:"), true); Eq(e.Want().Any(w => w.Button == 2), false); Square(2); Eq(e.Lines(2).Bottom.Contains("Hatchet: Axel Pain"), true);
for (var i = 0; i < 5; i++) Square(2); popup = false; Frames(0.2); Square(2); Eq(e.Lines(2).Bottom, "Sorcery's Axe: Ani Basher"); popup = false; Frames(0.2);
// a followed head piece
Square(5); Square(5); popup = false; Frames(0.1); Put(5, Say("cap")); Wear(1, bandana); Put(5, Say("bandana")); Wear(1, cap); Eq(list[5].Name, "\"cap\"");
// clear set
for (var i = 0; i < 32; i++) list[i] = none; e.Did(new(What.Clear, 0, none)); Frames(0.2); Eq(e.Book!.Rules.Count, 0); Eq(list[2].Empty, true);
// not ready: nothing changes, and gear seen then doesn't count
list[2] = axel; Square(2); popup = false; Frames(0.1); e.Seen(new(me, false, [0, 0, 0, 0, 0], false, 0, []), now += 5); Eq(e.Worn(0), sorcery);
// long lists fit
foreach (var g in Enumerable.Range(1, 12)) { Wear(0, 0x1030000 + g); Put(2, Skill(100 + g)); var l = e.Lines(2); Eq(l.Top.Length <= 56 && l.Bottom.Length <= 56, true); Eq(e.Mark > 0 && !l.Bottom[..e.Mark].Contains(',') && (e.Mark == l.Bottom.Length || l.Bottom[e.Mark..].StartsWith(", ") || l.Bottom[e.Mark..].StartsWith(" and ")), true); }
Console.WriteLine(e.Lines(2)); Eq(e.Lines(2).Bottom.EndsWith(" more"), true);
// the longest name and text, with more sets behind them than a line has room for
{
    var full = new Engine(Directory.CreateTempSubdirectory().FullName); var (who, at, say) = (Guid.NewGuid(), 0.0, Say("ABCDEFGHIJKLMNOPQRSTU"));
    var spear = Enumerable.Range(0x1040000, 90).First(g => Gear.Name(g) == "Million Dollar Spear");
    void Hold(int g) => full.Seen(new(who, true, [g, 0, 0, 0, 0], true, 0, Enumerable.Repeat(say, 96).ToArray()), at++);
    Hold(spear); full.Did(new(What.Square, 0, say)); full.Did(new(What.Set, 0, say));
    for (var more = 1; more <= 25; more++)
    {
        Hold(0x1030000 + more); full.Did(new(What.Set, 0, say)); Hold(spear);
        var l = full.Lines(0).Bottom; Eq(l.Length <= 56 && l.StartsWith("Million Dollar Spear: ") && l.EndsWith($" and {more} more"), true); Eq(full.Mark, l.Length - $" and {more} more".Length);
    }
}
foreach (var a in Enumerable.Range(0, 5)) foreach (var x in new[] { 4, 96 }) Eq(Gear.Part(a).Length <= 14, true);
// a weapon switch: told once, at once, and only for another weapon
e.Switched = false; gear[0] = hatchet; Frames(0.05); Eq(e.Switched, true); e.Switched = false; Frames(1); Eq(e.Switched, false);
gear[0] = 0; Frames(2); Eq(e.Switched, false); gear[0] = hatchet; Frames(1); Eq(e.Switched, false); gear[0] = 0; Frames(2); gear[0] = sorcery; Frames(0.1); Eq(e.Switched, true); e.Switched = false;
Wear(1, bandana); Wear(1, cap); Eq(e.Switched, false); player = Guid.NewGuid(); gear[0] = hatchet; Frames(1); Eq(e.Switched, false); player = me; gear[0] = sorcery; Frames(1); Eq(e.Switched, false);

// the hands, in a made-up memory: a camera 400 away that looks along +y, slightly from above
var memory = new Dictionary<long, byte[]>();
int Read(nint at, Span<byte> into) { foreach (var (from, d) in memory) if (at >= from && at + into.Length <= from + d.Length) { d.AsSpan((int)(at - from), into.Length).CopyTo(into); return into.Length; } return 0; }
void F(byte[] to, int at, params float[] v) { foreach (var x in v) { BitConverter.TryWriteBytes(to.AsSpan(at), x); at += 4; } }
void Q(byte[] to, int at, long v) => BitConverter.TryWriteBytes(to.AsSpan(at), v);
float[] Rows(Matrix4x4 m) => [m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24, m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44];
var spot = new Vector3(1000, 2000, 50);
var view = new Matrix4x4(1, 0, 0, 0, 0, 0, 1, 0, 0, -1, 0, 0, -1000, 130, -1600, 1);         // right, down, ahead
var clip = view * new Matrix4x4(500, 0, 0, 0, 0, 500, 0, 0, 2048, 2048, 1, 1, 0, 0, 0, 0);
long menu = 0x10000000, parts = 0x20000000, held = 0x30000000;
void Scene(bool town, float turn, params int[] by)
{
    memory.Clear(); var m = new byte[0xC000]; memory[menu] = m; if (town) m[0x7D08] = 2; m[0x5379] = 1;
    var (p, t, c, o) = town ? (0x6878, 0x6890, 0x7A90, 0x5760) : (0xADF0, 0xAE08, 0xB554, 0x6E10);
    F(m, p, spot.X, spot.Y, spot.Z); F(m, t, turn); F(m, c, Rows(view)); F(m, c + 0x40, Rows(clip));
    Q(m, o + 0xC8, 32); Q(m, o + 0xD0, parts); Q(m, o + 0xD8, 30); Q(m, o + 0x130, held); Q(m, o + 0x138, by.Length);
    var l = new byte[30 * 0x50]; memory[parts] = l; for (var i = 0; i < 30; i++) { F(l, i * 0x50 + 0x30, i, 0, 70); Q(l, i * 0x50 + 0x44, 1000 + i); }
    var h = new byte[Math.Max(1, by.Length) * 16]; memory[held] = h; for (var i = 0; i < by.Length; i++) { Q(h, i * 16, 77); BitConverter.TryWriteBytes(h.AsSpan(i * 16 + 8), by[i]); }
}
void Near(Vector3 a, Vector3 b) => Eq(Vector3.Distance(a, b) < 0.01f, true);
foreach (var town in new[] { true, false })
{
    var h = new Hands(Read); int At(int inTown, int inField) => town ? inTown : inField;
    Scene(town, MathF.PI / 2, 1021); Eq(h.Update((nint)menu), true); Eq(h.Wide, true); Eq(h.Places.Count, 1); Near(h.Places[0], spot + new Vector3(0, 21, 70)); Eq(h.Note, "30 parts, 1 held, 1 found");
    var middle = h.OnCanvas(spot); Eq(middle != null && Vector2.Distance(middle.Value.At, new(256, 224 + 500 * 80 / 400f)) < 0.01f && MathF.Abs(middle.Value.Unit - 1.25f) < 0.01f, true);
    Near(h.Guess(), spot + new Vector3(0, 0, 90)); Eq(h.OnCanvas(spot + new Vector3(0, -500, 0)), null); Eq(h.OnCanvas(spot + new Vector3(900, 0, 0)), null);
    Scene(town, 0, 1009, 1021); Eq(h.Update((nint)menu), true); Eq(h.Places.Count, 2); Near(h.Places[0], spot + new Vector3(9, 0, 70)); Near(h.Places[1], spot + new Vector3(21, 0, 70));
    void None(Action change) { Scene(town, 0, 1009); change(); Eq(h.Update((nint)menu), true); Eq(h.Places.Count, 0); }
    None(() => Scene(town, 0, 5)); None(() => Scene(town, 0)); None(() => Q(memory[menu], At(0x5828, 0x6ED8), -1)); None(() => Q(memory[menu], At(0x5838, 0x6EE8), 500)); None(() => Q(memory[menu], At(0x5898, 0x6F48), 9));
    None(() => memory.Remove(parts)); None(() => memory.Remove(held)); None(() => F(memory[parts], 9 * 0x50 + 0x30, float.NaN)); None(() => F(memory[parts], 9 * 0x50 + 0x30, 1e6f));
    Array.Clear(memory[menu]); Eq(h.Update((nint)menu), false); memory.Clear(); Eq(h.Update((nint)menu), false); Eq(h.Update(0), false);
}

// the spark: all shapes are convex enough to fill, finite and near the hand; the sound is a proper, soft wave
var most = 0; var file = new System.Text.StringBuilder();
foreach (var seed in Enumerable.Range(1, 200))
    for (var age = -0.01f; age < 1f; age += 0.016f)
    {
        var shapes = 0;
        Spark.Draw(new(500, 400), 2, age, seed, (points, c) =>
        {
            shapes++;
            foreach (var p in points) if (!(Vector2.Distance(p, new(500, 400)) < 200)) throw new Exception($"far {p}");
            if (!(c.W is >= 0 and <= 1)) throw new Exception("colour");
            if (seed == 1) file.AppendLine(FormattableString.Invariant($"{age} {c.X} {c.Y} {c.Z} {c.W} ") + string.Join(' ', points.ToArray().Select(p => FormattableString.Invariant($"{p.X} {p.Y}"))));
        });
        most = Math.Max(most, shapes); if (age is < 0 or >= Spark.Length) Eq(shapes, 0);
    }
Eq(most is > 60 and < 420, true);
var wave = Tone.Wave(1); Eq(BitConverter.ToInt32(wave, 4), wave.Length - 8); Eq(BitConverter.ToInt32(wave, 40), wave.Length - 44);
short Loudest(byte[] w) => Enumerable.Range(0, (w.Length - 44) / 2).Max(i => Math.Abs(BitConverter.ToInt16(w, 44 + 2 * i)));
Eq(Loudest(wave) is > 6000 and < 7000, true); Eq(Loudest(Tone.Wave(0.5f)) is > 3000 and < 3500, true);
// A player's own file: played at the set loudness, and left alone if it isn't a plain wave file
var own = Tone.Own(Tone.Wave(1), 0.5f)!; Eq(own.Length, wave.Length); Eq(Loudest(own) is > 3000 and < 3500, true); Eq(own.AsSpan(0, 44).SequenceEqual(wave.AsSpan(0, 44)), true);
Eq(Tone.Own([], 1), null); Eq(Tone.Own(new byte[100], 1), null); Eq(Tone.Own(wave[..^10], 1), null); Eq(Tone.Own(wave[..40], 1), null);
var odd = Tone.Wave(1); odd[34] = 8; Eq(Tone.Own(odd, 1), null); odd[34] = 16; odd[20] = 3; Eq(Tone.Own(odd, 1), null);
var loud = (string s) => Tone.Loud(System.Xml.Linq.XElement.Parse($"<settings>{s}</settings>"));
Eq(loud(""), 1f); Eq(loud("<mute>true</mute><se_volume>1</se_volume>"), 0f); Eq(loud("<mute>false</mute><se_volume>0.5</se_volume><interactions_se_volume>0.5</interactions_se_volume>"), 0.25f); Eq(Tone.Loud(null), 1f);
if (args.Length > 0) { File.WriteAllText(Path.Combine(args[0], "spark.txt"), file.ToString()); File.WriteAllBytes(Path.Combine(args[0], "spark.wav"), wave); }

// a damaged file is kept
File.WriteAllText(Path.Combine(folder, $"shortcuts-{me:N}.json"), "{oops"); var b = new Book(folder, me); Eq(b.Problem != null, true); Eq(File.Exists(Path.Combine(folder, $"shortcuts-{me:N}.json.unreadable")), true);
Console.WriteLine($"{n} checks passed");
