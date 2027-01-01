# Gear Specific Shortcuts

A [ChaosGate](https://github.com/dotChaosGate/ChaosGate) plugin for .hack//Epitaph. It lets a shortcut button hold something else with other gear, for example Axel Pain with a Hatchet and Ani Basher with a Sorcery's Axe.

1. Open **Shortcuts** in the game's menu and pick a button.
2. When the popup with Actions and Message opens, press **Square**. The box at the top says that the button now changes with your weapon. Square again goes on to head, body, hands, feet and off. The gear you are wearing comes first, in green. On the game screen, a shortcut for a piece of gear is green while you are wearing it (not where Custom HUD draws the shortcuts itself).
3. Set the button as usual. Put your other weapon on and set the same button again. From then on it changes along with your gear.

- With gear that the button was not set for, it stays as it was.
- A button follows one gear slot at a time.
- Choices are saved on your PC only, for each character, in the plugin's settings folder.
- The plugin's settings list all gear specific buttons and can turn each of them off.

When you switch weapons, a flash of light shows at your character's hand, with a soft sound. The switches "Weapon switch light" and "Weapon switch sound" are in the plugin's settings, and on the AddOns page if you have the AddOns Menu plugin. To hear a sound of your own instead, put it as `spark.wav` (16-bit PCM) into the plugin's settings folder.

Changing with the weapon and with armor is tested in game.

## What it changes, and what it doesn't

**This plugin changes what a shortcut button holds, not only how something looks.** It never uses a shortcut: every skill, item and message still takes the player's own button press, and the game still decides whether it can be used.

- It only puts in shortcuts that the player set on that button.
- Gear is never changed by the plugin.
- Nothing is sent to the server by the plugin, and no login data or server address is read.
- The game keeps its shortcuts in a file of its own on your PC. When the game saves that file, it holds what the buttons have at that moment.

## How it works

Instructions are replaced with `GameMemory.PatchCode` by jumps to blocks written with `GameMemory.WriteCodeCave`. Turning the plugin off restores all of them. No game files are changed.

- **Every frame, and when new gear arrives from the server:** a block notes the worn gear and the shortcuts for the plugin, and puts the player's choices for that gear into the game's shortcut list.
- **Shortcuts menu:** blocks note when a shortcut is set, a set is cleared, or Square is pressed. The box is drawn by the game's own functions. While the Custom HUD plugin draws the game's menus, this plugin draws the box itself, in that look.
- **Spark:** after a weapon switch, the plugin reads where the character's hands are from the model that the game has just drawn, and draws the spark there with the framework's drawing calls. No game code is changed for it.
- **Sound:** made by the plugin and played with Windows' `PlaySound`, as loud as the game's own effects are set.
- [`shortcuts.asm`](dev/shortcuts.asm) is the source of the machine code in `ShortcutCode.cs`, and [`build.py`](dev/build.py) assembles it with NASM.
- [`test_shortcuts.py`](dev/test_shortcuts.py) runs the game's own Shortcuts menu functions with it in an emulator.
- [`test`](test/Test.cs) checks what decides the buttons, the saved file, the place of the hands, the spark and its sound: `dotnet run --project test`.

Made for client 0.1.825a as updated on December 31, 2026. It is added only if the game code it relies on is exactly as in that version. After a game update it does nothing until it is updated, and says so in its settings.

## Build

With the .NET 8 SDK, against a ChaosGate checkout or an install:

```
dotnet build GearShortcuts -c Release -p:ChaosGateRepo=<full path to a ChaosGate checkout>
dotnet build GearShortcuts -c Release -p:ChaosGateFramework=<ChaosGate install>\framework
```

Written with AI (Claude).

## License

[MIT](LICENSE)
