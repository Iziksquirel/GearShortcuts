# Gear Specific Shortcuts

A [ChaosGate](https://github.com/dotChaosGate/ChaosGate) plugin for .hack//Epitaph. It lets a shortcut button hold something else with other gear, for example Axel Pain with a Hatchet and Ani Basher with a Sorcery's Axe.

1. Open **Shortcuts** in the game's menu and pick a button.
2. When the popup with Actions and Message opens, press **Square**. The box at the top says that the button now changes with your weapon. Square again goes on to head, body, hands, feet and off.
3. Set the button as usual. Put your other weapon on and set the same button again. From then on it changes along with your gear.

- With gear that the button was not set for, it stays as it was.
- A button follows one gear slot at a time.
- Choices are saved on your PC only, for each character, in the plugin's settings folder.
- The plugin's settings list all gear specific buttons and can turn each of them off.

Changing with the weapon and with armor is tested in game.

## What it changes, and what it doesn't

**This plugin changes what a shortcut button holds, not only how something looks.** It never uses a shortcut: every skill, item and message still takes the player's own button press, and the game still decides whether it can be used.

- It only puts in shortcuts that the player set on that button.
- Gear is never changed by the plugin.
- Nothing is sent to the server by the plugin, and no login data or server address is read.
- The game keeps its shortcuts in a file of its own on your PC. When the game saves that file, it holds what the buttons have at that moment.

## How it works

Instructions are replaced with `GameMemory.PatchCode` by jumps to blocks written with `GameMemory.WriteCodeCave`. Turning the plugin off restores all of them. No game files are changed.

- **Every frame:** a block notes the worn gear and the shortcuts for the plugin, and puts what the plugin chose into the game's shortcut list.
- **Shortcuts menu:** blocks note when a shortcut is set, a set is cleared, or Square is pressed. The box is drawn by the game's own functions. While the Custom HUD plugin draws the game's menus, this plugin draws the box itself, in that look.
- [`shortcuts.asm`](dev/shortcuts.asm) is the source of the machine code in `ShortcutCode.cs`, and [`build.py`](dev/build.py) assembles it with NASM.
- [`test_shortcuts.py`](dev/test_shortcuts.py) runs the game's own Shortcuts menu functions with it in an emulator.
- [`test`](test/Test.cs) checks what decides the buttons, and the saved file: `dotnet run --project test`.

Made for client 0.1.825a. It is added only if the game code it relies on is exactly as in that version. After a game update it does nothing until it is updated, and says so in its settings.

## Build

With the .NET 8 SDK, against a ChaosGate checkout or an install:

```
dotnet build GearShortcuts -c Release -p:ChaosGateRepo=<full path to a ChaosGate checkout>
dotnet build GearShortcuts -c Release -p:ChaosGateFramework=<ChaosGate install>\framework
```

Written with AI (Claude).

## License

[MIT](LICENSE)
