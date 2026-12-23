# Märchen Forest Trainer

[简体中文](README.md) | [繁體中文](README.zh-TW.md) | English | [日本語](README.ja.md) | [한국어](README.ko.md)

## Overview

A standalone Windows trainer for the 2021 Enhanced Edition of *Märchen Forest* (Steam AppID 1507720).

This project does not include the game itself. All game-related assets and copyrights belong to their respective rights holders, including PrimaryOrbit and Clouded Leopard Entertainment.

## Features

- **Fast Fishing**: hold the action key to always succeed and skip the bobber and direction checks; disable it to restore the original fishing flow.
- **Mylne Movement Speed Multiplier**: 1.0–5.0 with one decimal place, applied immediately.
- **Global Game Time Multiplier**: 0.5–5.0 with one decimal place, applied to global game time without affecting pause or menus.
- **Mylne Attribute Editing**: HP, Food and TP support changing only the maximum; Attack, Defense, Agility, Luck, AP, Level and EXP can be edited. EXP shows the amount needed for the next level and provides an add-EXP action.
- **All Items**: browse by category, search, choose an amount and add items; hover to see item descriptions.
- **Currency Editing**: enter Acorn and Silver Coin amounts on the first page to set them directly.
- **Infinite Holy Water**: keeps the Holy Water effect active while enabled; after disabling, disconnecting or exiting, it remains for 5 seconds.
- **Game Window Maximize**: click "Unlock Max" to switch to windowed mode, unlock the maximize button and maximize immediately; changing in-game display settings restores normal behavior.
- **Multi-language UI**: built-in Simplified Chinese, Traditional Chinese, English, Japanese and Korean; click the top-right button to cycle languages, and the last choice is remembered.
- **Auto Connect & Title Suffix**: attempts to connect once on startup; while connected, the game window title shows the current language's "✦ Cast Magic!" suffix.
- **GitHub & Version Check**: a GitHub repository button and a version status box are available in the top-right corner, automatically checking the latest Release.
- **Logging**: creates `MarchenForestTrainer.log` next to the trainer to record actions and errors.

## Usage

1. Launch the game and enter the title screen or load a save.
2. Run `MarchenForestTrainer.exe` and allow administrator permission in the UAC prompt.
3. The trainer tries to connect automatically; if it cannot, click "Connect" manually.
4. Save normally in-game after making changes.

## Notes

- Administrator permission is required to inject into a game process running as administrator.
- Disconnecting or closing the trainer restores Fast Fishing, time multiplier and movement speed; after disabling Infinite Holy Water, the buff remains for 5 seconds only.
- Attribute and item changes are written to the save; back up your save beforehand.

## Requirements

- Windows 10 or Windows 11 x64.
- .NET Framework 4.x.
- A purchased 64-bit Steam copy of *Märchen Forest* (2021 Enhanced Edition).

## Repository Layout

```text
marchen-trainer/
├─ assets/                  UI backgrounds, icons, language flags and other assets
├─ lang/                    Built-in language resource files
├─ scripts/                 Build, packaging and signing scripts
├─ src/
│  ├─ Bootstrap/            Native bootstrap code
│  ├─ Helper/               Managed backend injected into the game process
│  ├─ Trainer/              Trainer UI, message dialog, localization and injection client
│  └─ UiSnap/               Local UI rendering test tools
├─ LICENSE                  MIT license
└─ THIRD_PARTY_NOTICES.md   Third-party component notices
```

## License & Assets

The source code of this project is licensed under the [MIT License](LICENSE), Copyright (c) 2026 QiuHuang.

The copyrights of game backgrounds, character icons and other game assets belong to the original game rights holders or asset authors and are not covered by the MIT License. For third-party runtime components, see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
