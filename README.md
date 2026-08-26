# Breach of Contract

Breach of Contract sees you control a band of four poor mercenaries in a cyberpunk world, taking increasingly dangerous contracts to maintain their cybernetic equipment and earn their rent.

In this roguelike turn-based strategy game on a grid, the slightest miscalculation results in catastrophic death or debt. Adapt to various enemies, make use of environmental hazards, creatively use equipment and skills, so you can survive this capitalist dystopia and come out on top.

## Design

A run is a chain of **isolated fights**, not a continuous campaign map. You draft (or start with) a four-person roster, drop into a single hand-painted chunk, resolve combat, take rewards and level-ups, then load a new map. There is no overworld traversal between encounters.

Combat is **turn-based, cover-aware, and played on a flat 8-direction grid**
shown in a **3D orthographic isometric view** (no gameplay height). Each round is a player phase, then an enemy phase. During the player phase you can freely switch between unfinished mercs: moving does not lock the rest of the squad. Attacking or ending a turn completes that unit. When every living player unit is done, enemies act one by one.

The loop is built around scarcity and positioning:

- **Action economy.** Move, then spend the attack action (or end turn). Attack immediately ends that unit. Gadgets that spend the attack action (kick, grenade, hunker) compete with shooting.
- **Cover and hunker.** Adjacent cover and walls have facing. Hunkering makes a unit immune to weapon fire from any facing that currently grants a cover bonus. Grenades, barrels, and kicks still punish turtling.
- **Loadout.** Weapons, transferable gadgets, charge-based consumables, and permanent augmentations. Current kit includes a standard rifle, The Boot (knockback kick — leftover distance becomes damage, and unpainted map cells are void falls), frag grenades (Chebyshev blast, destroy cover, chain barrels), and Hunker.
- **Environment.** Hand-painted chunks: water costs extra movement, explosive barrels detonate in a radius, unpainted cells are void. Maps are authored in the in-editor chunk painter, not procedurally generated.
- **Enemies.** Authored unit definitions plus behavior patterns. Hovering or inspecting an enemy shows its intended path and attack line.
- **Progression.** After combat: encounter XP, unallocated points, pending level-ups, and perk choices. Then the roster is detached from the grid and dropped into the next isolated fight.

Fog of war, vision, and last-seen memory are implemented. Full vision is on by default; FOW is reserved for special levels.

## Architecture

This is a **simulation-first** Unity 6 (6000.4) project. World state is plain C# data. MonoBehaviours are adapters for input, animation, tiles, and UI. Visualisers and UI never mutate simulation state.

The Unity project lives in [`game2/`](game2/). Gameplay code lives in [`game2/Assets/Scripts/`](game2/Assets/Scripts/). Scene flow is `Bootstrap` → `MainMenu` → `Run`.

The full contributor contract is [`AGENT_ARCHITECTURE.txt`](AGENT_ARCHITECTURE.txt). The summary below matches that file.

### Layers

Dependencies flow **down only**. A lower layer never references a higher one.

| Layer | Role | Typical types |
| --- | --- | --- |
| Presentation | Read registries and events, draw | Visualiser, View, HUD, PlayerInputManager, CameraManager |
| Orchestration | Sequence phases, own Unity-only concerns | Manager, Controller, Bootstrapper, CommandProcessor |
| Domain systems | Pure C# rules, constructor-injected | System, Resolver, Executor, Validator, Factory, Generator, Ability |
| State stores | Add / remove / query only | Registry, Data, Instance, Unit, TileData |
| Authored content | Immutable ScriptableObjects | Definition, Library |

Hard rules:

- Domain systems never touch `Transform`, Scene, UI, Input, or `StartCoroutine`.
- Registries hold state, not gameplay formulas.
- Definitions are cloned into Instance/Data before anything mutates at runtime.
- The only allowed singleton is `PersistentBootstrapper`. Services are constructed in `SimulationBootstrapper.InitialiseServices` and subscribed in `WireEvents`.
- Player actions that change the world go through `ICommand` / `CommandProcessor` and `Ability`. Preview never executes.

### Type taxonomy

New types use the existing names rather than inventing parallel ones:

- **Definition / Library** — editor-authored content.
- **Instance / Data** — runtime copies and plain data bags.
- **Registry** — in-memory lookup (grid, units, vision, turns, …).
- **System** — rules (movement, cover, LOS, damage, knockback, hunker, …).
- **Manager** — phase sequencing or Unity hosts (run, combat, rewards, movement coroutines).
- **Factory / Generator** — construct units/abilities; assemble run content.
- **Visualiser / View** — read-only presentation.
- **Controller / Bootstrapper / Command / Ability** — intent, composition, and executable actions.

If a Manager starts growing hit-chance, pathfinding, or cover math, that math belongs in a System.

### Composition and game flow

`PersistentBootstrapper` lives in Bootstrap, survives scene loads, and owns `GameStateManager` plus `ApplicationFlowController`. `SimulationBootstrapper` is the run composition root: it news up every pure C# service, `Initialise`s MonoBehaviours, and wires events. Cross-system events are not subscribed inside system constructors.

`GameState` is the run phase machine: MainMenu → LoadingRun → (optional roster) → Combat → Reward → next fight, or Victory / Defeat. `RunManager` is the only class that advances that loop after roster confirm. Overlay menus (`PauseMenu`, unit management) are `MenuType`, not game phases.

Roster selection still exists but is skipped by default (`skipRosterSelection`), so combat starts with a uniform Operator squad.

### Player action pipeline

Input (Unity Input System) → controllers → `UseAbilityCommand` / `EndTurnCommand` → `Ability.Execute` → domain systems → registries. Combat HUD exposes Move, Attack, End Turn, plus one extra box per granted ability.

Examples of where rules actually live:

- **Move** — `MoveAbility` → `MovementManager` (animation) → `MovementSystem.CommitStep` → grid occupancy and vision updates.
- **Attack** — `AttackAbility` → `CombatExecutor` / `CombatResolver` (always hits unless hunker blocks the facing; damage is a range-band roll) → `DamageSystem`.
- **Kick** — `KnockbackSystem`; leftover knockback is HP; missing tiles are void deaths.
- **Grenade** — `AreaEffectSystem`, `ObstacleSystem`, `ExplosiveSystem`, then consumable spend.
- **Hunker** — `HunkerSystem` using the same facing math as `CoverSystem`.

Do not call `CommitStep`, `ApplyDamage`, or `EndTurn` from input or UI.

### World

`GridRegistry` is the spatial source of truth. `ChunkManager.LoadIsolatedMap` builds one painted `ChunkDefinition` into `TileData` (floor, obstacle, cover faces, movement cost). Only one chunk is loaded at a time. `VisionSystem` + `LOSSystem` fill `VisionRegistry` / `MemoryRegistry`; fog visualisers only read those stores.

### Adding content

Designer-tunable numbers belong on Definitions, not in code. New equipment is an `ItemDefinition` subclass plus an `Ability`, registered in `AbilityFactory`, mutated only through `EquipmentSystem`. New combat formulas go in `CombatResolver` (or a System it calls) so preview and execution share one path. New scripts go in the matching domain folder under `Assets/Scripts/` — not the scripts root.

## Repo layout

```
AGENT_ARCHITECTURE.txt   Full architecture contract for contributors
game2/                   Unity 6 project (open this folder in Unity Hub)
  Assets/Scripts/        Gameplay code, grouped by domain
  Assets/Chunks/         Hand-painted fight maps
  Assets/Scenes/         Bootstrap, MainMenu, Run
  Packages/              URP, 2D, Input System, TextMesh Pro, …
.cursor/rules/           Cursor rule that points agents at the architecture file
```

## Getting started

1. Install **Unity 6** — editor version **6000.4.8f1** (see `game2/ProjectSettings/ProjectVersion.txt`).
2. Clone this repository and open the **`game2`** folder in Unity Hub.
3. Enter play mode from `Assets/Scenes/Bootstrap.unity` (or `MainMenu.unity`).

Unity regenerates `Library/`, `Temp/`, `Logs/`, and `UserSettings/` locally. Those folders are gitignored; do not commit them. Keep `.meta` files for everything under `Assets/` and `Packages/`.

## Controls (combat)

| Input | Action |
| --- | --- |
| Left click | Select unit, confirm move / ability |
| Right click | Cancel targeting, or deselect |
| Middle mouse drag | Pan camera |
| Combat HUD / hotkeys | Arm Attack, Hunker, gadgets; End Turn |

Ignore clicks when the pointer is over UI. Move greys out after the unit has moved; Attack and item boxes grey out when the shared attack action is spent.
