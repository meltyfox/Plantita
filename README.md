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
| `Assets/Plantita/Scenes` | | Scenes. `Main` is the startup scene; `Sandbox/` holds test scenes for single systems. |
| `Assets/Settings` | | URP pipeline and renderer assets. |

Dependencies point one way: `Game` and `Editor` depend on `Sim`, never the reverse.

## Trying the sim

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
