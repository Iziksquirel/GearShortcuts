using ChaosGate;

namespace GearShortcuts;

public sealed class Plugin : IChaosPlugin
{
    private const string Title = "Gear Specific Shortcuts";
    private PluginContext _ctx = null!;
    private Engine _engine = null!;
    private readonly Shortcuts _game = new();
    private string _status = "Waiting for the game...";
    private string? _problem;
    private (int, string, string)? _shown;
    private bool _tried;

    public bool HasSettings => true;

    public void Initialize(PluginContext context)
    {
        _ctx = context;
        Directory.CreateDirectory(_ctx.ConfigDirectory);
        _engine = new(_ctx.ConfigDirectory);
        _ctx.Update += OnUpdate;
    }

    public void Dispose()
    {
        _ctx.Update -= OnUpdate;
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

        foreach (var e in _game.TakeEvents()) _engine.Did(e);
        var look = _game.TakeLook();
        if (look != null) _engine.Seen(look, _ctx.Game.Time);
        if (_engine.Changed && _engine.Book is { } book)
        {
            _engine.Changed = false;
            _game.Want(book.Player, _engine.Want);
        }
        if (look is { Ready: true, Popup: true })
        {
            var (top, bottom) = _engine.Lines(look.Button);
            if (_shown != (look.Button, top, bottom))
            {
                _shown = (look.Button, top, bottom);
                _game.Show(look.Button, top, bottom);
            }
        }
        if (_problem == _engine.Book?.Problem) return;
        _problem = _engine.Book?.Problem;
        if (_problem == null) return;
        _ctx.Log.Error(_problem);
        _ctx.Notify(Title, _problem, NotifyKind.Error);
    }

    public void Draw() { }

    public void DrawSettings()
    {
        Ui.TextWrapped(_status);
        if (_problem != null) Ui.TextWrapped(_problem);
        Ui.TextWrapped("In the game's Shortcuts menu, pick a button and press Square: it now changes with your weapon. Press Square again for head, body, hands, feet or off.");
        Ui.TextWrapped("Then set the button as usual, once with each piece of gear. With a piece that you have not set it for, it stays as it was.");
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
