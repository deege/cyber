# Cyber · Life™

A single-player first-person grid crawler. Vestige charges 980 credits to renew your existence. You have one. All transactions are fictional and offline.

## Run

Open the project in Unity **6000.7.0f1** with URP 17.7, Input System 6.7 and uGUI. Play `Assets/Scenes/SampleScene.unity`. The scene supplies the camera and pipeline. The hand-authored maps and building assemblies appear at runtime. Local Mac validation output lives under `Builds/Mac`. No store configuration is needed.

For a fresh checkout, restore the licensed Easy Save 3 plugin under `Assets/Plugins` and run `python3 Tools/import-art.py` from the root before opening Unity. It reads the licensed pack subset from `../synty-assets-library/Assets/Synty` (or pass that directory as the first argument), preserves prefab GUIDs and adapts local materials for the lightweight URP shader. Keep plugins and generated `LocalArt` out of version control.

## 0.3 · The Spill

Follow the grated walks over the flooded bays. Orange squares vent once. The HUD shows the direction and potential damage from an adjacent hazard. High Detection lets the party bypass it. Check the controls on the cleared square for Vestige's incident reports. When a Repo husk raises its arm, defend, move out of reach or finish it before its next attack.

`Runtime/Sewer` builds the catwalks and machinery bays around each existing grid. `SewerDetails` places section landmarks, `Resources/Sewer.hlsl` shades runoff and corroded surfaces, and `MutantMotion` animates turn results. The import script also uses PolygonSciFiHorror, AnimationGoblinLocomotion and the AnimationEmotesAndTaunts sample avatar. Rerun it when upgrading from 0.2.

Hazard sites use `trap` for the Detection threshold and `loss` for first-entry damage. A creature's `windupBonus` gives the party a warning turn before its stronger strike. Schema 1 saves retain their original party, enemies and discoveries. Previously visited cells stay clear.

## 0.2 · Arrears Row

Look up from billing for the FareWell express. Follow the lights past Clot Co and Pink Slip toward the courier. Street traffic and pedestrians are scenery. The guard and the train cannot block a turn. Settings controls sound and portal color. Civic PA notices stay readable with sound off.

The Cyber City demo informed the 2.5 m facade modules, 3 m storeys, layered balconies and violet haze. `Runtime/Street` assembles the buildings, `StreetLife` places props and lanes, and `StreetMotion` plays the retargeted walks and idles. `StreetLighting` paints static lamp spill into a 200 × 250 texture sampled by `Resources/Street.hlsl`. `Air.shader` handles exhaust, leaks, halos and contact shadows. `Soundscape` attaches local loops to areas, the train and visible enemies. The art importer also needs Synty's AnimationBaseLocomotion and the shared AnimationIdles avatar material.

## Play

Pick an alias and class, spend four points, then open the Life™ bill on your starting square. Cancel, meet the courier two squares north, take the flyer and go three more squares north. The hatch seals. Look for mint contact squares, shops ($) and amber ladders (H). Step onto a marked square to interact. Red marks revealed enemies. Ivy waits west of the courier and Hex northeast of Pink Slip. Dismissed companions wait at their original contact.

| Action | Keyboard and mouse | Controller | Touch |
|---|---|---|---|
| Step and strafe | WASD or arrows | Left stick | Movement pad |
| Turn 90° | Q / E | Shoulders | L 90 / R 90 |
| Look around | Drag the view | Right stick | Drag the view |
| Focus and choose | Tab, Enter or click | D-pad or right trigger, A | Tap |
| Sheet, inventory, rows | C / I / F | Select / Y / right stick click | Top bar |
| Back or pause | Esc | B / Start | Back / Pause |

In combat the active character spends one action. Select the enemy name to cycle targets. Attacks need a clear cardinal line. Close to one square or defend to draw melee enemies in. Only the lead can move or turn the party. Break contact around a corner or outside two squares. Spend AP on Attributes and SP on Training. Select worn gear to remove it. Use Inventory to install replacements. Landing stations restore critically low health. Save from Pause outside combat. Continue loads the last area entry, Load manual restores your chosen checkpoint.

## World

```text
             Arrears Row
        Intake ↓         ↑ Outfall
               1A        1B
               ↓         ↑
               2A        2B
               ↓         ↑
               3A → Sol → 3B
```

The city contains The Spill. Its upper shafts have disjoint grids. The wash is one connected bottom map. Sol can join or take the service crawlway. The return ladder requires rescue.

## Code map and authoring

- `Assets/Cyber/Rules` contains engine-independent C#. Content merges manifests and checks IDs, references and route reachability. State holds versioned snapshots and derived stats. Game and Combat process the same commands for both hosts.
- `Assets/Cyber/Resources/base.json` contains the base manifest and definitions. Rows run south to north. A cell is defined by `10*y+x`, with # for walls. A site can hold dialogue, a shop or a transition with a destination and arrival facing. An edge may require a quest flag. Spawn paths list patrol cells. Use stable IDs and additive manifests of the same schema under `Resources/Packs`. Include every collection, even empty ones. Scene IDs register separately from delivery. Only the base scene is shipped.
- `Runtime/Shell`, `Portal`, `Hud` and `PartyScreens` present the game. Controls shares project input actions. District builds the current area and dresses the sewer sections. Kit handles vendor pivots and portraits. Saves stores JSON through Easy Save under the persistent data path.
- `Tools/Sim` compiles the same rules and manifest with .NET 9. Policies follow an authored itinerary and choose builds, companions, rows, supplies, progression and combat. Paired seeds start at 1 with separate combat, patrol and check streams.

## Reproduce

```sh
dotnet run --project Tools/Sim -- 50 test replay
dotnet run --project Tools/Sim -- 50 trace > Builds/comparison.jsonl
dotnet run --project Tools/Sim -- 50 fixed trace > Builds/fixed.jsonl
dotnet run --project Tools/Sim -- 50 encounter
dotnet run --project Tools/Sim -- 50 dungeon
dotnet run --project Tools/Sim -- 1 test trace > Builds/traces.jsonl
```

Default runs compare tank and nano. Fixed gives both the same Tech start. Encounter stops after the first fight. Dungeon skips optional city stops. Test exercises focused assertions, solo classes, deliberate defeat and a full crew. Replay exports seed 1 commands and expected events. JSONL includes revisions, actions, events and end state. Simulation measures policy outcomes only.

For the local Mac smoke build, close the editor and run Unity with `-batchmode -quit -disableAudio -projectPath "$PWD" -executeMethod Cyber.LocalBuild.Smoke`. Run the resulting executable with `CYBER_CAPTURE="$PWD/Builds"` and `-disableAudio`, then again with the same environment plus `CYBER_RESUME=1`. The second process checks the saved snapshot and compares events before exercising defeat and recruitment. Alternatively set `CYBER_INPUT` to `touch`, `pad` or `keyboard` to drive the UI. Automated runs use separate test slots. The smoke harness is excluded from ordinary builds.
