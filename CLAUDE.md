# SolSurvivor: project rules

Read `PLAN.md` first. It says who owns which file and what is cut. `UI_STYLE.md` is the UI contract.

## Architecture (extend, never rebuild)
- Unity 6000.3.22f1 (6.3 LTS, URP). `Boot` in `Assets/AstroScout/Scripts/Core/Game.cs` builds everything from code. There are no prefabs.
- Never commit `Assets/Scenes/SampleScene.unity`. Never edit `Assets/AstroScout/Editor/DevBridge.cs`.
- Models, textures, sounds and music are procedural. The font is Nunito only. No NASA logos or insignia.
- Existing systems to extend:
  - `SpaceWeather.cs`: DONKI FLR, then CME, then the saved result, then the built-in X9.0.
  - The 4 worlds and 24 discoveries in `Data.cs`.
  - The vitals and rescue loop, hazards and the Scan-to-Survive suit mods in `Mission.cs`.
  - `Sfx.cs`, `Gfx.cs`, `Theme.cs` and `UIKit.cs`.

## Ownership (PLAN.md)
- **Huseyn:** `Core/Game.cs`, `Mission.cs`, `Data.cs` (gameplay lines), `Save.cs`, `GameInput.cs`, `DevHooks.cs`, `SpaceWeather.cs`, `SelfCheck.cs`, `Scripts/Player/*`.
- **Seymur:** `Scripts/World/*`, `Core/Gfx.cs`, `Shaders/*`, `Resources/AstroMats/*`, `Editor/AssetSetup.cs`, the look lines of `WorldDef`.
- **Jafar:** `Scripts/UI/*`, `Core/Loc.cs`, `Sfx.cs`, `README.md`, `PITCH.md`, `PLAN.md`.

Stay in the active owner's files. Flag any cross-owner change in the commit message and in that owner's plan file.

## UI and engine traps
- No `new Color(` in `Scripts/UI/{HUD,Screens,CardUI}.cs`. Use `Theme.*` tokens and the `UI.*` helpers.
- Panels are opaque. One Primary button per screen. Keep the screen centre clear. Use the single alert banner plus the flare strip under the compass.
- Never use `Physics.autoSyncTransforms`. Never await a pooled `Awaitable` twice, and pass `destroyCancellationToken`.
- DONKI parsing must handle null `linkedEvents`, empty `cmeAnalyses`, typo years (`0023-…`) and root `[...]` arrays (`SpaceWeather.Wrap`).

## Verify
- `grep -n "new Color(" Assets/AstroScout/Scripts/UI/{HUD,Screens,CardUI}.cs` after any UI edit.
- Drive the open Editor through `DevBridge/`:
  - `cmd.txt` takes `refresh`, `play` and `stop`.
  - `game.txt` takes `selfcheck`, `world moon`, `storm`, `flare X5.0`, `mod all|none`, `bot careful`, `shot <name>`, `log`.
  - Read the results in `DevBridge/log.txt`, `status.txt` and `shots/`.
- Zero Console errors on all 4 worlds. Run `graphify update .` after code edits.
