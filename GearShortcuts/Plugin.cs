using System.Numerics;
using AddOnsMenuEntry;
using ChaosGate;
using Hud = HudLook.Look;

namespace GearShortcuts;

public sealed class Config
{
    public bool Spark { get; set; } = true;
    public bool Sound { get; set; } = true;
}

public sealed class Plugin : IChaosPlugin
{
    private const string Title = "Gear Specific Shortcuts";
    private PluginContext _ctx = null!;
    private Engine _engine = null!;
    private readonly Shortcuts _game = new();
    private string _status = "Waiting for the game...";
    private string? _problem;
    private static readonly Vector4 Worn = new(0.42f, 0.95f, 0.45f, 1);          // the worn gear's words
    private (int, string, string, int)? _shown;
    private bool _tried;

    // The spark: when it started or 0, since when it waits for the hands or 0, and where they are
    private Config _config = new();
    private AddOnsEntry? _entry;
    private Hands _hands = null!;
    private SparkSound? _sound;
    private double _asked, _started;
    private readonly List<Vector3> _places = new();
    private string _found = "";

    public bool HasSettings => true;

    public void Initialize(PluginContext context)
    {
        _ctx = context;
        Directory.CreateDirectory(_ctx.ConfigDirectory);
        _engine = new(_ctx.ConfigDirectory);
        _sound = new(_ctx.ConfigDirectory);
        _config = _ctx.LoadConfig<Config>();
        _hands = new((at, into) => _ctx.Memory.ReadBytes(at, into));
        _entry = new AddOnsEntry("GearShortcuts", Title, () =>
        [
            $"Weapon switch light\t{AddOnsEntry.OnOff(_config.Spark)}\tA flash at your hand when you switch weapons",
            $"Weapon switch sound\t{AddOnsEntry.OnOff(_config.Sound)}\tA soft sound when you switch weapons",
        ], (row, _) =>
        {
            if (row == 0) _config.Spark = !_config.Spark; else _config.Sound = !_config.Sound;
            Save();
        });
        _ctx.Update += OnUpdate;
    }

    public void Dispose()
    {
        _ctx.Update -= OnUpdate;
        _entry?.Dispose();
        _sound?.Dispose();
        _engine.Flush();
        _game.Dispose();
    }

    private void OnUpdate()
    {
        if (!_ctx.Memory.Available) return;
        if (!_tried)
        {
            _tried = true;
            var result = _game.Add(_ctx.Memory);
            _ctx.Log.Info($"Shortcuts: {result}");
            _status = _game.Added ? "On." : "Not working. If the game was just updated, the addon needs an update too.";
            if (!_game.Added) _ctx.Notify(Title, _status, NotifyKind.Error);
        }
        if (!_game.Added) return;
        _game.Match(Hud.Shared);

        foreach (var e in _game.TakeEvents()) _engine.Did(e);
        var look = _game.TakeLook();
        if (look != null) _engine.Seen(look, _ctx.Game.Time);
        if (_engine.Changed && _engine.Book is { } book)
        {
            _engine.Changed = false;
            _game.Want(book.Player, _engine.Want());
        }
        if (look is { Ready: true, Popup: true })
        {
            var (top, bottom) = _engine.Lines(look.Button);
            if (_shown != (look.Button, top, bottom, _engine.Mark))
            {
                _shown = (look.Button, top, bottom, _engine.Mark);
                _game.Show(look.Button, top, bottom, _engine.Mark);
            }
        }
        FollowHands();
        if (_problem == _engine.Book?.Problem) return;
        _problem = _engine.Book?.Problem;
        if (_problem == null) return;
        _ctx.Log.Error(_problem);
        _ctx.Notify(Title, _problem, NotifyKind.Error);
    }

    /// <summary>After a weapon switch: waits a moment for the hands, starts the spark and keeps it at them.</summary>
    private void FollowHands()
    {
        var now = _ctx.Game.Time;
        if (_engine.Switched)
        {
            _engine.Switched = false;
            if (_config.Sound) _sound?.Play();
            if (!_config.Spark) return;
            (_asked, _started) = (now, 0);
            _places.Clear();
        }
        if (_asked == 0) return;
        if (now - _asked > Spark.Length + 0.3 || !_hands.Update(_game.MenuNow(now)))
        {
            (_asked, _started) = (0, 0);
            return;
        }
        if (_hands.Places.Count > 0)
        {
            _places.Clear();
            _places.AddRange(_hands.Places);
        }
        if (_started != 0 || (_places.Count == 0 && now - _asked < 0.15)) return;
        _started = now;
        if (_found != _hands.Note) _ctx.Log.Info($"Spark: {_found = _hands.Note}");
    }

    private void DrawSpark()
    {
        if (_started == 0) return;
        var now = _ctx.Game.Time;
        var age = (float)(now - _started);
        if (age >= Spark.Length) return;
        if (Hud.Begin("gearshortcuts-spark", _hands.Wide, 1, now))
        {
            var unit = Vector2.Distance(Hud.At(0, 0), Hud.At(0, 448)) / 448;
            void At(Vector3 place, int seed)
            {
                if (_hands.OnCanvas(place) is not var (at, size)) return;
                Spark.Draw(Hud.At(at.X, at.Y), unit * Math.Clamp(size, 0.25f, 2.5f), age, seed, (points, colour) => ChaosGate.Draw.Polygon(points, colour));
            }
            var number = (int)(_started * 1000);
            foreach (var place in _places) At(place, number++);
            if (_places.Count == 0) At(_hands.Guess(), number);
        }
        Hud.End();
    }

    private void Save()
    {
        try { _ctx.SaveConfig(_config); }
        catch (Exception e) { _ctx.Log.Error(e, "The options could not be saved"); }
    }

    public void Draw()
    {
        if (!_game.Added) return;
        DrawSpark();
        DrawBox();
    }

    /// <summary>The box in Custom HUD's look, only while Custom HUD draws the Shortcuts page. Without it the game draws the box.</summary>
    private void DrawBox()
    {
        if (_shown is not var (_, top, bottom, mark) || !Hud.Shared || _game.Box(_ctx.Game.Time) is not { } box) return;
        if (Hud.Begin("gearshortcuts-box", box.Wide, box.Scale, _ctx.Game.Time))
        {
            Vector2 corner = Hud.At(4, 88), end = Hud.At(508, 88);          // as wide as Custom HUD's page, where that page starts
            var (width, pad, row) = (end.X - corner.X, 12 * Hud.S, 22 * Hud.S);
            Hud.Panel(corner, width, 2 * row + pad, box.Frame);
            var y = corner.Y + pad / 2 + row / 2;
            var room = width - 2 * pad;
            // The first line is two texts with spaces between them
            var gap = top.IndexOf("  ", StringComparison.Ordinal);
            if (gap < 0) Hud.Text(corner.X + pad, y, top, Hud.Gold, box.Text, room);
            else
            {
                Hud.Text(corner.X + pad, y, top[..gap], Hud.Gold, box.Text, room / 2);
                Hud.Text(end.X - pad, y, top[gap..].Trim(), Hud.Gold, box.Text, room / 2, 1);
            }
            Hud.Text(corner.X + pad, y + row, bottom, mark, Worn, Hud.White, box.Text, room);
        }
        Hud.End();
    }

    public void DrawSettings()
    {
        Ui.TextWrapped(_status);
        if (_problem != null) Ui.TextWrapped(_problem);
        Ui.TextWrapped("In the game's Shortcuts menu, pick a button and press Square: it now changes with your weapon. Press Square again for head, body, hands, feet or off.");
        Ui.TextWrapped("Then set the button as usual, once with each piece of gear. With a piece that you have not set it for, it stays as it was.");
        var (spark, sound) = (_config.Spark, _config.Sound);
        if (Ui.Checkbox("Weapon switch light: a flash at your hand", ref spark) | Ui.Checkbox("Weapon switch sound", ref sound))
        {
            (_config.Spark, _config.Sound) = (spark, sound);
            Save();
        }
        if (_engine.Book is not { } book) return;
        int? remove = null;
        foreach (var (button, rule) in book.Rules)
        {
            Ui.Separator();
            Ui.TextWrapped($"{Book.ButtonName(button)}: changes with {Gear.Part(rule.Part)}");
            foreach (var (gear, shortcut) in rule.With) Ui.TextWrapped($"    {Gear.Name(gear)}: {shortcut.Name}");
            if (Ui.Button($"Same with all gear##{button}")) remove = button;
        }
        if (remove is { } r) _engine.Remove(r);
    }
}
