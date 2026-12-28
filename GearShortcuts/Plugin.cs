using System.Numerics;
using ChaosGate;
using Hud = HudLook.Look;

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
        _game.Match(Hud.Shared);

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

    /// <summary>The box in Custom HUD's look, only while Custom HUD draws the Shortcuts page. Without it the game draws the box.</summary>
    public void Draw()
    {
        if (!_game.Added || _shown is not var (_, top, bottom) || !Hud.Shared || _game.Box(_ctx.Game.Time) is not { } box) return;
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
            Hud.Text(corner.X + pad, y + row, bottom, Hud.White, box.Text, room);
        }
        Hud.End();
    }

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
