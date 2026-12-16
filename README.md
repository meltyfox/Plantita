# Plantita

A small greenhouse-nursery sim prototype in Unity 6.7 (URP). Design: [docs/GDD.md](docs/GDD.md).

## Requirements

- Unity **6000.7.0f1** (see `ProjectSettings/ProjectVersion.txt`)
- Git LFS (`git lfs install` once per machine) for models, textures and audio

## Project layout

Code is organised by feature, with one assembly per layer:

| Folder | Assembly | What goes there |
|---|---|---|
| `Assets/Plantita/Sim` | `Plantita.Sim` | Pure C# simulation. No `UnityEngine` reference (enforced by the asmdef and a test). |
| `Assets/Plantita/Game` | `Plantita.Game` | MonoBehaviours, views and input adapters that drive and display the sim. |
| `Assets/Plantita/Editor` | `Plantita.Editor` | Editor windows, inspectors and validation tools. Editor-only. |
| `Assets/Plantita/Tests/EditMode` | `Plantita.Tests.EditMode` | Fast tests of the sim core, run without entering Play Mode. |
| `Assets/Plantita/Tests/PlayMode` | `Plantita.Tests.PlayMode` | Smoke tests that need the player loop. |
| `Assets/Plantita/Content` | | Data and art per feature, such as species definitions with their stage prefabs and materials. |
| `Assets/Plantita/Scenes` | | Scenes. `Greenhouse` is the game scene (first in the build list); `Sandbox/` holds test scenes for single systems. |
| `Assets/ThirdParty` | | Imported CC0 asset packs, with a README per pack giving source and licence. |
| `Assets/Settings` | | URP pipeline and renderer assets. |

Dependencies point one way: `Game` and `Editor` depend on `Sim`, never the reverse.

## Playing the greenhouse

Open `Assets/Plantita/Scenes/Greenhouse.unity` and press Play. Pick a seed in the tray at the bottom, then click or tap a bed: an empty bed is planted (and the seed paid for), a growing plant is watered, and a grown plant is harvested with a 1 to 3 star quality. Dry (light brown) soil means the plant is thirsty and growing slower. The front row is in full sun, the middle row is part shade and the back row is shaded.

Customers post orders on the board: a species, a quantity, a minimum star rating and a deadline. A harvest goes to the best-paying order it qualifies for automatically; anything no order wants sells at the species' price. Filled orders raise reputation, missed ones lower it, and higher reputation brings bigger orders. Bamboo and Tomato are bought in the **Shop**. The top bar shows money, reputation and the day, with pause, normal and fast buttons (**Space**, **1** and **3** on a keyboard). The HUD switches to a single-column layout on a portrait phone.

Tuning lives in ScriptableObjects and can be edited during Play: species in `Content/Plants/<Species>/<Species>.asset` (growth, needs, seed cost, sell price, unlock cost) and money, orders and day length in `Content/Economy/EconomySettings.asset`. Species icons are rendered from the 3D models with **Plantita > Content > Render Species Icons**.

## Adding third-party models

Models go under `Assets/ThirdParty/<Author>/`. Anything under `Assets/ThirdParty/Quaternius/` picks up the `Editor/Import/QuaterniusModelImport` preset on import (Preset Manager filter). Then run **Plantita > Import > Use Shared Palette Materials For Quaternius Models** so the model uses the shared colour materials in `Quaternius/Palette`. The EditMode content tests fail if either step was missed.

## Trying the sim on its own

Open `Assets/Plantita/Scenes/Sandbox/PlantGrowth.unity` and press Play. A basil plant grows from seed to mature in one minute of sim time. **Space** pauses, **1** is normal speed and **3** is triple speed. Edit `Content/Plants/Basil/Basil.asset` during Play and the plant picks up the new stage lengths on the next tick.

## Running the tests

In the editor: **Window > General > Test Runner**, then Run All on the EditMode and PlayMode tabs.

From the command line (Unity must be closed for this project):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults editmode-results.xml
```

Use `-testPlatform PlayMode` for the PlayMode suite.

## CI

`.github/workflows/tests.yml` runs both suites with [GameCI](https://game.ci) on every push and pull request. It needs the `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` repository secrets.
