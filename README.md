# Hologram Aligner

Client plugin for Space Engineers 1, loaded by [Pulsar](https://github.com/SpaceGT/Pulsar). Rotate and move the hologram of a projector directly in the world, instead of using the sliders in the terminal.

## Controls

On foot, with no block in hand:

| Input | Effect |
| --- | --- |
| **H** | Start / finish. Takes the projector you aim at, otherwise the closest one with a hologram (100 m) |
| **Block rotation keys** (as set in the game options, default Ins/Del/Home/End/PgUp/PgDn or Ctrl+WASDQE) | Rotate by 90°, in the same direction as a block |
| **Mouse wheel** | Move by one block along the view direction |
| **Shift + mouse wheel** | Move by 5 blocks |

## Good to know

- The hologram rotates around its center. The game itself uses the first block of the blueprint.
- The game limits the offset to 50 blocks per axis. At the limit the hologram can no longer turn exactly around its center.
- It changes the same settings as the sliders, through the same game function, so they are saved and synchronized as usual. Access to the projector is required.
- It pauses while a block or a pasted grid is being placed, and ends on entering a cockpit or more than 300 m away.
- Holograms of console blocks snap to steps of 90°.
- On an unexpected error the plugin turns itself off and logs the reason, marked with `[HologramAligner]`.

## Compared to Multigrid Projector

[Multigrid Projector](https://github.com/viktor-ferenczi/se-multigrid-projector) has an **Align Projection** button in the terminal, which also uses the block rotation keys. It captures all input, and the movement keys move the hologram. This plugin is a small alternative without the other features: it starts with a key instead of the terminal, you can keep walking around while aligning, the mouse wheel moves the hologram, and it rotates around its center.

## How it works

The plugin has no Harmony patches, no reflection and no dependencies.

## Build and test

```
dotnet build ClientPlugin -c Release
dotnet run --project Tests -c Release
```

The game folder is detected from Steam, override it with `-p:Bin64="<path>\Bin64"`. The tests check the rotation arithmetic against the math library of the game.

## License

[MIT](LICENSE)
