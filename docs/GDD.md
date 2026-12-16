# Plantita: Game Design Document (draft v0.2)

> Draft for review. Items marked **(guess)** are assumptions to confirm or change.

**Working title:** Plantita

**Goal:** a small, polished Unity sim built solo in about 6 weeks **(guess: part-time, ~15 to 20 h/week)** that shows a studio clean, data-driven Unity architecture, not just a playable toy.
**Engine target:** Unity 6.7 LTS, URP, C#, Rider. New Input System. 3D low-poly, angled top-down camera (confirmed).
**Art:** free CC0 asset packs (see section 6). No custom art; the goal is a clean, consistent look, not art skills.

### Who this is for
- **Primary:** [Mythwright, Senior Engineer](https://apply.workable.com/mythwright/j/6C24211C71/). Mythwright is a Steam-focused publisher/developer of simulation, management and strategy games, so a systemic sim is a direct match. The posting stresses scalable systemic architecture in Unity, rapid prototyping, optimisation, live iteration, tools that let designers and artists work without an engineer, build pipelines, and data/telemetry/playtest feedback loops. See the mapping table below.
- **Secondary:** indie and mobile Unity roles. That adds touch input, UI that scales across screen sizes, and a performance budget that holds up on a mid-range phone.

| Mythwright posting asks for | Where the prototype shows it |
|---|---|
| Scalable, systemic architecture in Unity | Pure C# sim core in its own assembly, event-driven views, everything tunable in ScriptableObjects (M1, M3) |
| Rapid prototyping and live iteration | Balance values editable at runtime with instant effect; in-game debug panel for time scale, spawning plants and orders (M1, M4) |
| Designers and artists iterating without an engineer | Species editor with validation and growth preview; new species added with no code (M4) |
| Optimisation | 500+ plant stress scene profiled with before/after numbers (M5) |
| Build servers, source control, stable builds | GitHub repo with LFS; GameCI runs tests and builds on every push (M0, M4) |
| Data, telemetry and playtest feedback loops | Local telemetry log of session events (orders missed, money curve, time per day) plus an editor window that charts it for balancing (M4) |
| Integrating third-party assets | CC0 asset packs brought into one consistent look; import settings preset (M2, M5) |
| DLC and port releases | Species content packs loaded via Addressables as a mock "DLC" (stretch); desktop-to-Android port with touch and scalable UI (M5) |
| Feasibility input and briefing contractors | `docs/` holds short tech notes per system (trade-offs, what was cut and why) and an asset integration guide: import presets plus an editor validator that flags bad scale, materials or naming on external models (M4, M5) |

---

## 1. Concept options

| | Concept | Pitch | Strength for a portfolio | Risk |
|---|---|---|---|---|
| **A** | **Greenhouse Nursery** *(recommended)* | Grow plants, meet customer orders, expand the greenhouse. | Lots of small data-driven systems (species, growth, needs, orders) on one clear tick-based sim. Easy to test. Cozy, readable at a glance. | Genre is common; polish and tooling have to carry it. |
| B | Corner Café Tycoon | Set menus, serve customer queues, hire staff. | Agent AI (NavMesh, state machines), queues, economy. | Customer/staff AI and animation eat time fast. |
| C | Tiny Mill | Build production chains (wheat > flour > bread) on a grid. | Systemic depth, scales to Jobs/Burst for many entities. | Building/placement UX and balancing are large for a few weeks. |

**Why A:** the sim core is pure C# that can be unit tested without the scene, the content is naturally ScriptableObject-driven, and the scope can grow or shrink by adding species and upgrades rather than new systems. B and C carry more AI and UX work that doesn't show more Unity skill.

---

## 2. Plantita (Greenhouse Nursery concept): the game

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
| **Greenhouse grid** | Beds/pots on a grid; zones have light/temperature; sprinklers and lamps affect neighbours. | Grid data model, raycast selection, new Input System with mouse and touch action maps |
| **Orders & economy** | Order generator weighted by unlocked species and reputation; money, reputation, shop. | SO-driven tables, events (C# events or SO event channels) |
| **Upgrades** | Unlockable equipment and species with costs and effects. | SO definitions with effect modifiers |
| **UI** | HUD (money, day, time controls), order board, shop, plant inspector. Layout scales from 16:9 desktop to phone portrait/landscape with safe areas. | **UI Toolkit** (UXML/USS) with data binding, responsive layout |
| **Save/load** | Serialize sim state (plants, grid, money, orders, time) to JSON; versioned format. | `JsonUtility` or Newtonsoft JSON, `Application.persistentDataPath`, save versioning |
| **Tooling** | Custom species editor (preview growth curve, validate data), sim debug window (live plant stats, fast-forward). | `EditorWindow`, custom inspectors (UI Toolkit), `[CreateAssetMenu]`, validation |
| **Tests** | Deterministic sim tests (growth, orders, economy, save round-trip) plus a couple of PlayMode smoke tests. | Unity Test Framework (EditMode + PlayMode), seeded RNG |
| **Performance** | Budget: 60 fps with 500+ plants on desktop and on a mid-range Android phone **(guess at target)**. Profile and fix hot spots. | Profiler, Frame Debugger, GPU instancing / SRP Batcher, object pooling, avoiding GC allocs in the tick |
| **Telemetry** | Logs gameplay events (order filled/missed, money, day length) to a local JSON file; editor window charts runs for balancing. Backend could be swapped for Unity Analytics later. | Interface-based service, editor charts (UI Toolkit) |
| **Live tuning & debug** | Runtime debug panel: time scale, spawn plants/orders, give money; edits to ScriptableObjects apply while playing. | Runtime UI Toolkit panel, `OnValidate`, conditional compilation for dev builds |
| **Build & CI** | Automated test run and Windows build on push; Android build on demand. | GameCI GitHub Actions **(guess: needs a Unity licence secret in repo settings)** |

**Architecture notes**
- Separate assemblies: `Sim.Core` (pure logic, no `UnityEngine` where practical), `Sim.Unity` (views, adapters), `Sim.Editor`, `Sim.Tests`.
- View layer listens to sim events; sim never references views. This is what makes the tests and the debug tooling cheap.
- All tunable numbers live in ScriptableObjects, not code.
- Content can also be exported/imported as JSON, which shows a path to modding support (common in Steam sim/management games).

---

## 4. Scope and milestones

| # | Milestone | Est. | Deliverable | Unity skills it shows |
|---|---|---|---|---|
| M0 | Project setup | 0.5 wk | Unity 6.7 LTS + URP project, folders, asmdefs, test assemblies, `.gitignore`/LFS, README, GameCI workflow running tests on push | Project structure, assembly definitions, Test Framework, build pipeline |
| M1 | Sim core + one plant | 1 wk | Tick system, time controls, one species growing through stages in a test scene; first EditMode tests | Plain C# sim decoupled from MonoBehaviour, ScriptableObjects, EditMode tests |
| M2 | Greenhouse interaction | 1 wk | Grid, plant/water/harvest via mouse and touch, 3 to 4 species using CC0 models, needs and quality | New Input System (mouse + touch), raycasting, prefab variants, data-driven content |
| M3 | Orders, economy, UI | 1 wk | Order board, money, shop, HUD and inspector in UI Toolkit, scaling to phone screens | UI Toolkit (UXML/USS, binding, responsive layout), event-driven architecture |
| M4 | Save/load, tooling, telemetry | 1.25 wk | Day-end autosave, load menu, versioned saves; species editor and sim debug window; runtime debug panel; telemetry log + balancing chart window; CI builds | Serialization, save migration, `EditorWindow`, custom inspectors, telemetry, CI builds |
| M5 | Performance + polish | 1 wk | Stress scene (500+ plants) profiled on desktop and Android; upgrades; juice (tweens, particles, audio); Windows build and an Android APK; gameplay video; README with architecture diagram and profiler before/after | Profiling and optimisation, mobile build settings, URP polish, presentation |
| Stretch | Extras | as time allows | Cross-breeding traits; 5,000+ plants with Jobs/Burst; Addressables for species content; JSON content mods loaded at runtime; Steamworks achievements | Jobs/Burst, Addressables / DLC packaging, modding, Steam integration |

**Total:** ~5.75 weeks core **(guess)**. If time is short, cut M5 juice before cutting tests or tooling; those are the parts reviewers look at.

**Out of scope:** multiplayer, procedural greenhouse layout, character controller, monetization, iOS build, store releases.

---

## 5. Answered questions
1. **2D or 3D:** 3D low-poly.
2. **Target roles:** Mythwright Senior Engineer first (mapping table in the intro; telemetry, live tuning and CI added to core), kept relevant for indie and mobile Unity roles (touch input, scalable UI, Android build, performance budget).
3. **Art:** free asset packs, chosen for a consistent look.

---

## 6. Art: free asset packs

Pick one main style and stick to it; mixing packs is what makes a prototype look janky.

| Pack | Licence | Use | Link |
|---|---|---|---|
| Quaternius **Stylized Nature MegaKit** (free tier) | CC0 | Plants, flowers, bushes, rocks for growth stages | [quaternius.com](https://quaternius.com/packs/stylizednaturemegakit.html) |
| Kenney **Nature Kit** (330 assets) | CC0 | Extra foliage, pots, ground tiles; fallback if the Quaternius free tier is too small | [kenney.nl](https://kenney.nl/assets/nature-kit) |
| Kenney **Food Kit** | CC0 | Harvested produce (fruit, vegetables) for orders and UI icons | [kenney.nl](https://kenney.nl/assets/food-kit) |
| Kenney **Furniture Kit** | CC0 **(guess: licence not re-checked)** | Greenhouse props: tables, shelves, crates | [opengameart.org](https://opengameart.org/content/furniture-kit) |

**Look:** one shared colour-palette material (or a small set) across all models, soft URP lighting with baked ambient, a simple glass-greenhouse shell built from primitives. Render plant icons for the UI from the 3D models with an editor tool, which also shows off tooling.
