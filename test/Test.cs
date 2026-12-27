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
void Frames(double s) { for (var t = 0.0; t < s; t += 0.05) { now += 0.05; for (var i = 0; i < 96; i++) if (e.Want(i) is { } w && e.Book!.Player == player) list[i] = w; e.Seen(new(player, true, [.. gear], popup, 2, [.. list]), now); } }
void Put(int b, Shortcut s) { list[b] = s; e.Did(new(What.Set, b, s)); Frames(0.1); }
void Square(int b) { popup = true; Frames(0.1); e.Did(new(What.Square, b, none)); Frames(0.1); }
void Wear(int part, int g) { gear[part] = g; Frames(1.2); }
void Start() { Array.Fill(list, none); list[2] = axel; list[3] = Item(10, 0); }

Eq(axel.Name, "Axel Pain"); Eq(ani.Name, "Ani Basher"); Eq(Gear.Name(hatchet), "Hatchet"); Eq(Gear.Name(sorcery), "Sorcery's Axe"); Eq(Item(10, 0).Name, "Health Drink"); Eq(Say("Hi!").Name, "\"Hi!\""); Eq(none.Equals(new Shortcut(new byte[22])), true);
Eq(Book.ButtonName(0), "Set 1, L1 + Circle"); Eq(Book.ButtonName(95), "Set 3 Alternate, R2 + Cross");

// Izik's example: Hatchet has Axel Pain, the Sorcery's Axe gets Ani Basher
Start(); Frames(2); Eq(e.Lines(2).Top.StartsWith("Square:"), true);
Square(2); Eq(e.Lines(2), ("Changes with: Weapon        Square: Head", "Hatchet: Axel Pain")); popup = false; Frames(0.1);
Wear(0, sorcery); Eq(list[2], axel); Eq(e.Lines(2).Bottom, "Sorcery's Axe: Axel Pain, Hatchet: Axel Pain");
Put(2, ani); Eq(list[2], ani); Wear(0, hatchet); Eq(list[2], axel); Wear(0, sorcery); Eq(list[2], ani); Eq(list[3].Name, "Health Drink");
Eq(e.Lines(2).Bottom, "Sorcery's Axe: Ani Basher, Hatchet: Axel Pain");
Wear(1, cap); Eq(list[2], ani);                                       // other places don't matter
gear[0] = hatchet; Frames(0.1); gear[0] = sorcery; Frames(0.3); Eq(list[2], ani);      // too short to count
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
Eq(e.Lines(2).Top.EndsWith("off"), true); Square(2); Eq(e.Lines(2).Top.StartsWith("Square:"), true); Eq(e.Want(2), null); Square(2); Eq(e.Lines(2).Bottom.Contains("Hatchet: Axel Pain"), true);
for (var i = 0; i < 5; i++) Square(2); popup = false; Frames(0.2); Square(2); Eq(e.Lines(2).Bottom, "Sorcery's Axe: Ani Basher"); popup = false; Frames(0.2);
// a followed head piece
Square(5); Square(5); popup = false; Frames(0.1); Put(5, Say("cap")); Wear(1, bandana); Put(5, Say("bandana")); Wear(1, cap); Eq(list[5].Name, "\"cap\"");
// clear set
for (var i = 0; i < 32; i++) list[i] = none; e.Did(new(What.Clear, 0, none)); Frames(0.2); Eq(e.Book!.Rules.Count, 0); Eq(list[2].Empty, true);
// not ready: nothing changes, and gear seen then doesn't count
list[2] = axel; Square(2); popup = false; Frames(0.1); e.Seen(new(me, false, [0, 0, 0, 0, 0], false, 0, []), now += 5); Eq(e.Worn(0), sorcery);
// long lists fit
foreach (var g in Enumerable.Range(1, 12)) { Wear(0, 0x1030000 + g); Put(2, Skill(100 + g)); var l = e.Lines(2); Eq(l.Top.Length <= 56 && l.Bottom.Length <= 56, true); }
Console.WriteLine(e.Lines(2)); Eq(e.Lines(2).Bottom.Contains('+'), true);
foreach (var a in Enumerable.Range(0, 5)) foreach (var x in new[] { 4, 96 }) Eq(Gear.Part(a).Length <= 14, true);
// a damaged file is kept
File.WriteAllText(Path.Combine(folder, $"shortcuts-{me:N}.json"), "{oops"); var b = new Book(folder, me); Eq(b.Problem != null, true); Eq(File.Exists(Path.Combine(folder, $"shortcuts-{me:N}.json.unreadable")), true);
Console.WriteLine($"{n} checks passed");
