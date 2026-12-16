# Unity Sim Prototype: Game Design Document (draft v0.1)

> Draft for review. Items marked **(guess)** are assumptions to confirm or change.

**Goal:** a small, polished Unity sim built solo in about 4 to 5 weeks **(guess: part-time, ~15 to 20 h/week)** that shows a studio clean, data-driven Unity architecture, not just a playable toy.
**Engine target:** Unity 6.7 LTS, URP, C#, Rider. New Input System. **(guess: 3D low-poly top-down; 2D would also work)**

---

## 1. Concept options

| | Concept | Pitch | Strength for a portfolio | Risk |
|---|---|---|---|---|
| **A** | **Greenhouse Nursery** *(recommended)* | Grow plants, meet customer orders, expand the greenhouse. | Lots of small data-driven systems (species, growth, needs, orders) on one clear tick-based sim. Easy to test. Cozy, readable at a glance. | Genre is common; polish and tooling have to carry it. |
| B | Corner Café Tycoon | Set menus, serve customer queues, hire staff. | Agent AI (NavMesh, state machines), queues, economy. | Customer/staff AI and animation eat time fast. |
| C | Tiny Mill | Build production chains (wheat > flour > bread) on a grid. | Systemic depth, scales to Jobs/Burst for many entities. | Building/placement UX and balancing are large for a few weeks. |

**Why A:** the sim core is pure C# that can be unit tested without the scene, the content is naturally ScriptableObject-driven, and the scope can grow or shrink by adding species and upgrades rather than new systems. B and C carry more AI and UX work that doesn't show more Unity skill.

---

## 2. Greenhouse Nursery: the game

**Fantasy:** you run a small plant nursery. Each day, orders come in; you plant, water, light and harvest to fill them before they expire, then spend profit on new species, pots and upgrades.

**Core loop (one in-game day ≈ 3 to 5 min, guess):**
1. Read the order board (species, quantity, quality, deadline, reward).
2. Buy seeds and plant them in pots/beds.
3. Tend: water, move to light/shade, fertilize. Plants grow on a sim tick based on how well their needs are met.
4. Harvest and fill orders. Quality affects payout.
5. Spend money on upgrades (sprinklers, grow lamps, more beds, new species). Day ends, auto-save.

**Win/lose:** no hard fail. Soft goal: reach a reputation tier within N days **(guess)**. Missed orders cost reputation.

---

## 3. Systems

| System | Description | Key Unity tech |
|---|---|---|
| **Sim core** | Fixed-rate tick (e.g. 4 Hz) separate from frame rate; time scale (pause, 1x, 3x). Plain C# classes, no MonoBehaviour dependency. | Assembly definitions, plain C# + thin MonoBehaviour adapters |
| **Plant species** | Growth stages, needs (water, light, temperature), grow time, value, visuals per stage. | `ScriptableObject` definitions, prefab/mesh refs per stage |
| **Needs & growth** | Each plant scores how well needs are met each tick; score drives growth rate and final quality. | Data-driven curves (`AnimationCurve`) on the SO |
| **Greenhouse grid** | Beds/pots on a grid; zones have light/temperature; sprinklers and lamps affect neighbours. | Grid data model, raycast selection, new Input System |
| **Orders & economy** | Order generator weighted by unlocked species and reputation; money, reputation, shop. | SO-driven tables, events (C# events or SO event channels) |
| **Upgrades** | Unlockable equipment and species with costs and effects. | SO definitions with effect modifiers |
| **UI** | HUD (money, day, time controls), order board, shop, plant inspector tooltip. | **UI Toolkit** (UXML/USS) with data binding |
| **Save/load** | Serialize sim state (plants, grid, money, orders, time) to JSON; versioned format. | `JsonUtility` or Newtonsoft JSON, `Application.persistentDataPath`, save versioning |
| **Tooling** | Custom species editor (preview growth curve, validate data), sim debug window (live plant stats, fast-forward). | `EditorWindow`, custom inspectors (UI Toolkit), `[CreateAssetMenu]`, validation |
| **Tests** | Deterministic sim tests (growth, orders, economy, save round-trip) plus a couple of PlayMode smoke tests. | Unity Test Framework (EditMode + PlayMode), seeded RNG |
| **Build & CI** *(stretch)* | Automated test run and build on push. | GameCI GitHub Actions **(guess: needs a Unity licence secret)** |

**Architecture notes**
- Separate assemblies: `Sim.Core` (pure logic, no `UnityEngine` where practical), `Sim.Unity` (views, adapters), `Sim.Editor`, `Sim.Tests`.
- View layer listens to sim events; sim never references views. This is what makes the tests and the debug tooling cheap.
- All tunable numbers live in ScriptableObjects, not code.

---

## 4. Scope and milestones

| # | Milestone | Est. | Deliverable | Unity skills it shows |
|---|---|---|---|---|
| M0 | Project setup | 0.5 wk | Unity 6.7 LTS + URP project, folders, asmdefs, test assemblies, `.gitignore`/LFS, README | Project structure, assembly definitions, Test Framework setup |
| M1 | Sim core + one plant | 1 wk | Tick system, time controls, one species growing through stages in a test scene; first EditMode tests | Plain C# sim decoupled from MonoBehaviour, ScriptableObjects, EditMode tests |
| M2 | Greenhouse interaction | 1 wk | Grid, plant/water/harvest via mouse, 3 to 4 species, needs and quality | New Input System, raycasting, prefab variants, data-driven content |
| M3 | Orders, economy, UI | 1 wk | Order board, money, shop, HUD and inspector in UI Toolkit | UI Toolkit (UXML/USS, binding), event-driven architecture |
| M4 | Save/load + tooling | 0.75 wk | Day-end autosave, load menu, versioned saves; species editor and sim debug window | Serialization, save migration, `EditorWindow`, custom inspectors |
| M5 | Polish + showcase | 0.75 wk | Upgrades, juice (tweens, particles, audio), a short gameplay video, README with architecture diagram | URP polish, particles, audio, presentation |
| Stretch | Extras | as time allows | Cross-breeding traits; 1,000+ plants with Jobs/Burst; Addressables for species content; GameCI pipeline | Jobs/Burst profiling, Addressables, CI |

**Total:** ~5 weeks core **(guess)**. If time is short, cut M5 juice before cutting tests or tooling; those are the parts reviewers look at.

**Out of scope:** multiplayer, procedural greenhouse layout, character controller, monetization, mobile build.

---

## 5. Open questions for Adam
1. 3D low-poly or 2D? (Affects art time more than code.)
2. Any specific job postings to tailor to (e.g. mobile, DOTS, live-ops tooling)? That could move a stretch item into core.
3. Art source: free asset packs (e.g. Kenney, guess) or primitives plus shaders?
