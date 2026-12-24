# Hologram Aligner

Client plugin for Space Engineers 1, loaded by [Pulsar](https://github.com/SpaceGT/Pulsar). Rotate and move the hologram of a projector directly in the world, instead of using the sliders in the terminal.

## Controls

On foot, with no block in hand:

| Input | Effect |
| --- | --- |
| **\\** on US keyboards, **^** on German ones | Start / finish. Takes the projector you aim at, otherwise the closest one with a hologram (100 m, on servers see below). The key [can be changed](#change-the-key) |
| **Block rotation keys** (as set in the game options, default Ins/Del/Home/End/PgUp/PgDn or Ctrl+WASDQE) | Rotate by 90°, in the same direction as a block |
| **Mouse wheel** | Move by one block along the view direction |
| **Shift + mouse wheel** | Move by 5 blocks |

## Good to know

- The hologram rotates around its center. The game itself uses the first block of the blueprint.
- The game limits the offset to 50 blocks per axis. At the limit the hologram can no longer turn exactly around its center.
- It changes the same settings as the sliders, through the same game function, so they are saved and synchronized as usual. Access to the projector is required.
- On a multiplayer server you have to stay within about 15 m of the grid with the projector, or of a grid connected to it. The server ignores changes from farther away, so the alignment ends there. In single player and for the host this limit does not apply.
- It pauses while a block or a pasted grid is being placed, and ends on entering a cockpit or when you are too far away (300 m, on servers about 15 m).
- Holograms of console blocks snap to steps of 90°.
- On an unexpected error the plugin turns itself off and logs the reason, marked with `[HologramAligner]`.

## Change the key

The first start creates `HologramAligner.cfg` in `%AppData%\SpaceEngineers`. Set another key there and restart the game:

```
ToggleKey=NumPad5
```

Key names: `A` to `Z`, `D0` to `D9` for the number row, `NumPad0` to `NumPad9`, `F1` to `F24`, `OemPipe` (default), `OemQuotes`, `OemQuestion` and the other names of the `MyKeys` enum of the game. By default the game already uses every letter and most of the F keys, and such a key would do both. If the name is not valid, the plugin uses the default key and logs it.

Known cases to look out for:

- **You also use [Toolbar Manager](https://github.com/viktor-ferenczi/se-toolbar-manager).** It opens its block search with the same key by default, so one press would do both. Set another key in one of the two plugins.
- **You play on native Linux with a German keyboard.** Keys are mapped by their position on a US keyboard there, so `OemPipe` is the **#** key next to Enter, not **^**.

## Compared to Multigrid Projector

[Multigrid Projector](https://github.com/viktor-ferenczi/se-multigrid-projector) has an **Align Projection** button in the terminal, which also uses the block rotation keys. It captures all input, and the movement keys move the hologram. This plugin is a small alternative without the other features: it starts with a key instead of the terminal, you can keep walking around while aligning, the mouse wheel moves the hologram, and it rotates around its center.

Do not use both on the same projector at the same time, they would overwrite each other's changes. Finish one alignment before starting the other.

## How it works

The plugin has no Harmony patches, no reflection and no dependencies. The only file it reads or writes is its settings file.

## Build and test

```
dotnet build ClientPlugin -c Release
dotnet run --project Tests -c Release
```

The game folder is detected from Steam, override it with `-p:Bin64="<path>\Bin64"`. The tests check the rotation arithmetic against the math library of the game, and the settings file.

## License

[MIT](LICENSE)
