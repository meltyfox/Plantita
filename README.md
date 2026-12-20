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
| `Assets/Plantita/Scenes` | | Scenes. `Greenhouse` is the game scene (first in the build list). |
| `Assets/ThirdParty` | | Imported CC0 asset packs and OFL fonts, with a README per pack giving source and licence. |
| `Assets/Settings` | | URP pipeline and renderer assets. |

Dependencies point one way: `Game` and `Editor` depend on `Sim`, never the reverse.

## Playing the greenhouse

Open `Assets/Plantita/Scenes/Greenhouse.unity` and press Play. You run a houseplant nursery: twelve bench slots under glass, front row in full sun and the back row shadier. A day lasts three seconds, weeks have seven days and seasons thirteen weeks; the top bar shows money, reputation, today's outside temperature and the date, with pause, normal and fast buttons (**Space**, **1** and **3** on a keyboard).

Pick a species and a source in the tray at the bottom (**Plugs**, **Seed** or **Mother plant**; greyed-out species can't be grown that way), then click or tap an empty slot to start it. A tray grows through propagating, liner, finished and overgrown. Tapping a tray waters it; selecting it shows its needs and the actions that apply: water, pot on (when a liner tray is full, which pays for pots and thins it out), take cuttings (from a mother plant, into the nearest free slot) and sell. Bubbles over the slots flag the most urgent job: ready to sell, ready to pot on, cuttings ready, dry, too cold, too hot, or thirsty a day before it dries. Water, light and temperature each affect growth, and the weakest of them sets the pace.

Finished trays sell to a supermarket contract (offers appear on the board; tap one to accept, then deliver the plants per delivery before each deadline) or to the shop buyer, who visits each Monday with a wish list of species, quantities and minimum stars. Missed deliveries cost reputation. The game starts with a pothos mother plant and a tray of its cuttings. The HUD switches to a single-column layout on a portrait phone.

Tuning lives in ScriptableObjects and can be edited during Play: species in `Content/Plants/<Species>/<Species>.asset` (tier, stage lengths, plants per slot, sources, needs curves, temperature range and prices) and money, contracts, the buyer, weather and heating in `Content/Economy/EconomySettings.asset`. Species icons are rendered from the 3D models with **Plantita > Content > Render Species Icons**.

## Adding third-party models

Models go under `Assets/ThirdParty/<Author>/<Pack>/`, with a README giving the source and licence. Anything under `Assets/ThirdParty/IsaLousberg/HousePlants/` picks up the `Editor/Import/HousePlantsModelImport` preset on import (Preset Manager filter), which scales the models and points their material at the pack's shared `Palette/HousePlants.mat`. A new pack needs its own preset and Preset Manager entry the same way. The EditMode content tests fail if a model keeps its own embedded material.

## Running the tests

In the editor: **Window > General > Test Runner**, then Run All on the EditMode and PlayMode tabs.

From the command line (Unity must be closed for this project):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults editmode-results.xml
```

Use `-testPlatform PlayMode` for the PlayMode suite.

## CI

`.github/workflows/tests.yml` runs both suites with [GameCI](https://game.ci) on every push and pull request. It needs the `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` repository secrets.
