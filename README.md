# Distant Worlds 2 — Brazilian Portuguese

A Brazilian Portuguese (pt-BR) translation of Distant Worlds 2, as a code mod, published on the Steam Workshop as
[**Português do Brasil (pt-BR)**](https://steamcommunity.com/sharedfiles/filedetails/?id=3848883367). Requires the [DW2 Mod Launcher](https://github.com/lucky-wolf/DW2-Mod-Launcher/releases). Tested with Distant Worlds 2 version 1.3.8.8.

It only changes text. The game's data files are never copied, so game updates and balance changes keep working,
and one version covers the base game and every DLC: entries for a DLC you don't own simply find nothing.

## How it works

- **Interface text** (`text\GameText.pt-BR.txt`, plus our own fixes in `text\GameText.pt-BR.overrides.txt`):
  answered through the game's `TextResolver.GetText`, read with the game's own parser.
- **Names and descriptions of game data** (components, research, hulls, resources, facilities, governments...,
  `text\data\*.json`): applied by type + id, only when the game's current English matches the entry, both in the
  loaded data and in the galaxy's copy. The English goes back before a save and the translation returns right
  after, so saves never carry the translation.
- **Other mods**: `translations\pt-BR\<mod>` holds what the launcher reads (its own window, and the settings and text
  of Settings Keeper, Music Box, the Refreshed mods and our own); `src\ModTexts.cs` swaps the texts that Refreshed Comms and
  Refreshed Galaxy and Overlays keep in their code.
- `tools\build-data.ps1` builds `text\data\*.json` from the upstream translation's XML files, taking only text fields.

Text created before the mod was enabled (messages, faction requests, trade offers already in a save) stays in English;
everything new comes in Portuguese.

## Build and install

```powershell
.\install.ps1          # builds, copies to <game>\mods\DW2PtBr and lists it in mods.json
.\install.ps1 -Mark    # development: translated text shows as ^text, English fallbacks as ~text
.\tools\build-thumbnail.ps1   # renders tools\thumbnail.html to preview.jpg, the Workshop image
```

## Credits and license

The translation text is based on the work of **isyuricunha**:
https://github.com/isyuricunha/distant-worlds-2-traducao-portugues-brasileiro (AGPL-3.0, commit `86165046`).

This mod is licensed under the **GNU Affero General Public License v3.0** (see `LICENSE`).

Made with the help of Claude (Anthropic).
