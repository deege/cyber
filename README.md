# Terms of Survival

A single-player first-person grid crawler. Vestige charges 980 credits to renew your existence. You have one. All transactions are fictional and offline.

## Created
- Created on 2026-12-22 17:54:53 -0700.

## Run

Open the project in Unity **6000.7.0f1** with URP 17.7, Input System 6.7 and uGUI. Play `Assets/Scenes/SampleScene.unity`. The scene supplies the camera and pipeline. The hand-authored maps and building assemblies appear at runtime. Local Mac validation output lives under `Builds/Mac`. No store configuration is needed.

For a fresh checkout, restore the licensed Easy Save 3 plugin under `Assets/Plugins` and run `python3 Tools/import-art.py` from the root before opening Unity. It reads the licensed pack subset from `../synty-assets-library/Assets/Synty` (or pass that directory as the first argument), preserves prefab GUIDs and adapts local materials for the lightweight URP shader. Keep plugins and generated `LocalArt` out of version control.

## 0.8 · Player experience preview

**First impressions** — Vestige infers consent from your pulse. The animated guest login is entirely local and asks for no credentials. The menu overlooks Arrears Row. Loading a save or changing districts or floors shows the destination and a fictional sponsor. These screens advance automatically. Tap, click, press Space, Enter or Escape, or use controller confirm or cancel to skip. Reduced motion bypasses the login and holds the menu camera still.

The [roadmap](ROADMAP.md) separates this first pass from the remaining work. The 0.8.30 preview uses HONETi’s Blue Sci-fi GUI Kit (297446) for tinted controls, frames, navigation icons and Orbitron headings. Rerun the importer with `Honeti/ScifiBlueGUI` beside `Synty` in the shared library. It preserves the sprite borders and copies the font license into ignored `LocalArt/Portal`. The existing Synty pack supplies equipment icons. The right panel groups your party, objective or encounter, actions and movement. **Journal** tracks objectives and crew favors. Dialogue saves choices and replies. Activity shows events since starting or loading. **Settings → Accent** cycles through Cyber green, Amber and Ice. The build version appears at the bottom right of the main menu. **Hide HUD** keeps names, HP bars and essential actions visible. Group encounters list each enemy’s name and health bar in the upper left. The crosshair and overhead arrow identify the selected enemy. **Target** groups its health bar, attack reach and nano damage reduction. **Acting** shows whose turn it is. **Up next** lists the remaining turns this round. **Vent** interrupts visible enemies and previews the HP cost to the party leader. A warning triangle identifies an enemy charging a sweep. Tap the eye to restore the panel. In compact mode the heart shows HP and the bolt shows nano energy. **Actions** opens the six combat controls. From left to right the top row is weapon, class ability and nano. The bottom row is defend, use item and change row. **Hide Actions** keeps the weapon available. Controls sit inside an extra margin within the device safe area.

**Guided opening** starts new characters at the Life™ invoice. Choose **Cancel Life™** to get the refusal and courier lead. Back closes the invoice without making a choice. Guidance follows the last input device through recruitment, equipment, the first fight and salvage. It ends at the first descending ladder. Toggle it during registration or in Pause in Arrears Row or Intake 01. Saves remember the choice. Older saves start with guidance off.

**Journal → Statement** shows gross salvage, Life™ withholding, sales and expenses. Each companion favor has an optional filing fee of 5–9 cr. Talk shows the price and the balance after payment. Older saves carry their previous balance into the statement. Both chapters remain playable without purchases.

**Search remains** after combat to recover credits and ammunition. The window groups defeats on your square and up to three unobstructed squares along each cardinal direction. Life™ deducts one credit per enemy. XP is immediate. **Collect all** transfers the net payment and rounds. **Back** leaves the loot in place, even across saves. Space or X opens the receipt when no other interaction is available.

**Supplies** — New Medics wear SteadyHand gloves (+5 Ranged) and a Strike shield. The clinic sells the gloves separately. Ad vectors and Repo clerks each drop five rounds. Ammunition costs 2 cr per round or 9 cr for six. At the Outfall lift, each conscious member gets a minimum charge of 12 NE divided by the number of conscious members. Higher charges stay intact.

The dialysis sign and lift strips in Hollow Mile change when the ward breaker comes online. The numbered Birth Vault tanks identify individual lots.

**Bosses** broadcast a warning when they enter their second phase. OR-9 books the row with the weakest patient. Move out of that row before surgery. At half health it sacrifices armor to sweep both rows. The Trustee gives up nano resistance and spends up to 2 NE per victim to repair 2 HP per NE. Spend energy before seizure to deny repairs. Use **Inspect** for a free preview of the selected target, costs and damage. In compact mode open **Actions** first. **Sheet → Branches** shows the four foundations and their exclusive specializations.

**Exploration** — In Cold Storage (02 A), take the familiar east gate or follow the amber pipe from the primer west of the landing. The shortcut changes the water level in Backwash (02 B). Flood control offers a free release. The longer crew walk rejoins the north route and has a shift board worth reading. No map purchase is required. Look for the leaking seam in Intake and the blank ledger beyond the Birth Vault parts shelf, too.

**Rules 1.18** — When three or more crew are conscious, Vestige applies group coverage. After the first hit on a boss in an initiative round, further hits on that boss deal one-third damage, rounded down to at least one. This replaces the aide discount. Check **Inspect** for current damage. **Use item** shows available ClotCo patches at one-third protagonist HP or below, otherwise Ampoules when the active character has under 2 NE. Choose the recipient in Inventory. Weightless rounds still fit in an overloaded pack.

Open **Settings** from the main menu or Pause. **Frame rate** switches between 30 and 60 FPS immediately and remembers the target on this device. Mobile defaults to 30 FPS and desktop to 60. **Text size** offers 100%, 115% and 130% for interface text. Tight labels still fit their controls. **High contrast** darkens panels and brightens borders and text. **Reduce motion** snaps camera movement and turns, holds portraits and damage numbers still, and removes weapon swings and impact flashes. Characters still walk and attack. Changes stay on this device across restarts. **Restore defaults** resets display and sound without changing language or saves.

**Sound** mutes and restores the mix. Adjust **Music**, **Effects** (including creature calls and notices) and **Ambience** (traffic, trains and pumps) independently in 10% steps. Four location themes share a 96 BPM clock with the combat and boss layers. Creature calls are positional. Music dips during attack warnings and fades back up after the strike or interruption. The test harness stays muted.

Open **Credits** from the main menu or results to see the Deege Games credit and the four starting classes.

**Feedback** is available from the main menu, Pause and results. Choose Bug report, Balance or Suggestion. The preview includes the game version. Turn on **Details** to include platform and screen size, plus area, turn, class and party size during a run. **Copy report** copies the template. **Open email draft** opens your mail app addressed to `support@deege.games`. Add your answers there and decide whether to send. Terms of Survival sends nothing automatically and attaches no files.

## 0.7 · Local demo

For the 0.8.30 playtest round, use the [player introduction](Playtests/Start.md) and keep the [facilitator guide and tracking sheets](Playtests/README.md) separate.

Run both chapters from New game. At the first Success, select **Follow Sol** to keep your party and begin the next chapter. Open **Field guide** for routes and controls. Save manually before replacing a run. The rescue reflects whether Sol followed you or met you under the tracks. The last broadcast closes the demo with a disputed copy of the opening invoice.

- **0.3 Combat** — Claims aides halve damage to allies. Select an enemy by name. Breach interrupts a charge once until that enemy strikes. Cover and Foam block Repo husk pushes and Repo clerk sight jams. Defend also clears a jam. Use Breach, spend Override once per enemy per fight, or vent a live pipe. Defend restores 2 NE. Ad vectors resist nano damage and drop ammo. ClotCo OR-9 guards the outfall.
- **0.4 Party** — Formation → Debrief appears after a companion’s discovery. Keep their partner in the active party to hear the follow-up. Wounded characters lower their heads at one-third health. Formation → Talk shows personal requests, reactions and paired conversations. Take a companion to the named site and use Help there to earn a permanent perk. Learn a foundation on the Training tab, then choose one permanent specialization per row on Branches. Equipment previews weapons, shields and selected accessories.
- **0.5 Economy** — Life™ withholds 1 cr per kill. Coverage sells WhereAmI™ after the city and Intake map trial, ClotCo Plus™ treatment discounts, FareWell Premium transit and single-claim Recall™ for companions. The other passes last one run. BurnRate v3 does 80% of v1 damage before resistance, rounded down, at the same price for one less NE.
- **0.6 Expansion** — Sol waits at 4,7 after rescue. Walk from 1,7 or take FareWell at 5,5. Rue (1,2) and Ada (5,2) join at level 3 in Hollow Mile with two attribute and two skill points to spend. Power the ward at 5,4. Enter the Birth Vault at 2,6, unseal the aisles at 1,3, collect the registry at 3,6 and take the radio lift at 5,1. Broadcast at 2,5.

The local Mac demo builds to `Builds/Mac/Terms of Survival Demo v0.8.30.app` and uses `-executeMethod Cyber.LocalBuild.Demo` in place of Smoke below. It excludes the test harness and temporarily sets the Mac bundle ID to `games.deege.cyber.demo` for the build. No distribution signing, notarization, store upload or paid integration is configured.

## The Spill

Follow the grated walks over the flooded bays. Orange squares vent once. The HUD shows the direction and potential damage from an adjacent hazard. High Detection lets the party bypass it. Check the controls on the cleared square for Vestige's incident reports. When a Repo husk raises its arm, defend, move out of reach or finish it before its next attack.

`Runtime/Sewer` builds the catwalks and machinery bays around each existing grid. `SewerDetails` places section landmarks, `Resources/Sewer.hlsl` shades runoff and corroded surfaces, and `MutantMotion` animates turn results. The import script also uses PolygonSciFiHorror, AnimationGoblinLocomotion and the AnimationEmotesAndTaunts sample avatar. Rerun it when upgrading from 0.2.

Hazard sites use `trap` for the Detection threshold and `loss` for first-entry damage. A creature's `windupBonus` gives the party a warning turn before its stronger strike. Schema 1 saves retain their original party, enemies and discoveries. Previously visited cells stay clear.

## 0.2 · Arrears Row

Look up from billing for the FareWell express. Follow the lights past Clot Co and Pink Slip toward the courier. Street traffic and pedestrians are scenery. The guard and the train cannot block a turn. Civic PA notices stay readable with sound off.

The Cyber City demo informed the 2.5 m facade modules, 3 m storeys, layered balconies and violet haze. `Runtime/Street` assembles the buildings, `StreetLife` places props and lanes, and `StreetMotion` plays the retargeted walks and idles. `WalkMotion` uses the walk clips’ forward root motion for pedestrians and enemies, turns them before travel and stops at the exact destination. Rerun the importer to include the root-motion clips. `StreetLighting` paints static lamp spill into a 200 × 250 texture sampled by `Resources/Street.hlsl`. `Air.shader` handles exhaust, leaks, halos and contact shadows. `Soundscape` attaches local loops to areas, the train and visible enemies. The art importer also needs Synty's AnimationBaseLocomotion and the shared AnimationIdles avatar material.

## Play

Pick an alias and class, spend four points and enter Arrears Row. If guidance is off, open Life™ billing on your starting square. Cancel, meet the courier two squares north, take the flyer and go three more squares north. The hatch seals. Ivy waits west of the courier and Hex northeast of Pink Slip. Dismissed companions wait at their original contact, except Sol who returns to Arrears Row after rescue.

Select the **minimap** or **Field guide** to see a larger map, coordinates and a symbol key. North stays up. The white arrow shows your position and facing. A blue flag marks the objective when there’s one destination. Mint bubbles, carts and chests mark contacts, shops and supplies. Amber pins mark travel, triangles warn of hazards and bars block passage. Red crosshairs mark revealed enemies. Step onto a site to interact. After the map trial ends, route directions and controls for your current device remain available for free.

| Action | Keyboard and mouse | Controller | Touch |
|---|---|---|---|
| Step and strafe | WASD or arrows | Left stick | Movement pad |
| Turn 90° | Q / E | Shoulders | Swipe left or right across the view, or tap a curved arrow |
| Toggle panel | H | Left stick click | Hide HUD / eye icon |
| Interact or attack | Space | X | Contact or Attack |
| Select enemy | Click a foe or its card. T cycles, Shift+T reverses | Flick the right stick toward a foe, cycle with left trigger or use D-pad and A | Tap a foe or its card |
| Combat actions | 1–6 in panel order | Focus and A | Actions in compact mode |
| Look around | Drag the view | Hold the right stick | Hold for 0.35 seconds, then drag |
| Focus and choose | Tab or Shift+Tab, Enter or click | D-pad or right trigger, A | Tap |
| Sheet, inventory, rows | C / I / F | Select / Y / right stick click | Sheet / Pack / Rows |
| Back or pause | Esc | B / Start | Back / Pause |
| Quick screenshot (desktop and Steam Deck) | P | Start then Y in gameplay, Y in menus | Pause → Screenshot |

Compact Actions focuses the first available action. Closing it returns focus to the toggle. Guided opening and High contrast add text labels to the icons. High contrast keeps these labels after Intake.

**Desktop and Steam Deck** — Choose **Pause → Screenshot** or turn on **Settings → Screenshot icon** for a camera button on both HUD layouts. It starts off and stays on this device. Choose **Capture with HUD** for the current layout or **Capture without HUD** for a full-width view without controls, targets or damage numbers. Capturing from Pause resumes play. Quick shortcuts save the current view immediately. New PNGs go to `Pictures/Terms of Survival`. Existing files stay in `Pictures/Cyber`.

**iPhone and iPad** — Use the device’s system screenshot controls. The game does not request Photos access.

**Pause → Save game** offers three manual slots outside combat. Your original manual save appears in slot 1. The separate autosave updates when starting a run or entering an area, including the return with Sol. Loading that checkpoint restores Success and its chapter choice. Starting over asks before replacing an existing autosave. **Continue** opens the newest usable save. **Load game** lets you inspect the party, location, turn, credits and local save time. Confirm before replacing or deleting a manual save or loading over paused progress. **Retry checkpoint** reloads the last area entry or the save you loaded in that area.

With the panel hidden, swipes starting in the bottom third step or strafe. Start above that strip to turn or look around. The six combat shortcuts are attack, class ability, nano, defend, item and change row. **Actions** also exposes Vent when available.

In combat the active character spends one action. Target selection is free. The crosshair marks the current target. Inspect previews damage, nano energy (NE) costs and reasons an action is unavailable. Defend shows how much energy it can restore. The camera looks toward a visible target. Movement and front-row protection still follow the party’s facing. Attacks need a clear cardinal line. Ranges display in metres at the current map scale. One step covers 5 m outdoors or 3.6 m underground. Close to one square or defend to draw melee enemies in. Only the lead can move or turn the party. Break contact around a corner or outside two squares. Spend AP on Attributes and SP on Training. Select worn gear to remove it. Inventory and shops compare gear for the selected crew member. Check the gains and losses, including any displaced shield. Purchases go into the pack. Equip them in Inventory outside combat. Landing stations restore critically low health. Save from Pause outside combat.

## World

```text
             Arrears Row ←→ Hollow Mile ←→ Birth Vault
        Intake ↓         ↑ Outfall
               1A        1B
               ↓         ↑
               2A        2B
               ↓         ↑
               3A → Sol → 3B
```

The city contains The Spill. Its upper shafts have disjoint grids. The wash is one connected bottom map. Sol can join or take the service crawlway. The return ladder requires rescue.

## Code map and authoring

- `Assets/Cyber/Rules` contains engine-independent C#. Content merges manifests and checks IDs, references and route reachability. State holds versioned snapshots and derived stats. Game, Combat and Salvage process the same commands for both hosts.
- `Assets/Cyber/Resources/base.json` contains the base manifest and definitions. Rows run south to north. A cell is defined by `10*y+x`, with # for walls. A site can hold dialogue, a shop or a transition with a destination and arrival facing. A `control` site locks in its first successful flag. Choices can name a prerequisite flag in `requires` and give a retry clue in `fail`. An edge opens with its `key` flag. With `blockedBy` it starts open, shuts when that flag is set and reopens with the key. Spawn paths list patrol cells. Use stable IDs and additive manifests of the same schema under `Resources/Packs`. Include every collection, even empty ones. Scene IDs register separately from delivery. Only the base scene is shipped.
- `Runtime/FrontDoor` draws the login, title panel and transfers. `District` frames the live city. The player icon is `Assets/Cyber/AppIcon.png`.
- `Runtime/Street` keeps one inactive Arrears Row while the party is away. It pauses street animation, restores lighting and checks residents against the returning party. Changing language or receiving a low-memory warning drops the inactive city.
- `Runtime/Shell`, `Portal`, `Hud` and `PartyScreens` present the game. `Settings` applies device preferences stored by `Preferences` in PlayerPrefs. `Orientation` draws the invoice and derives guidance from the current save and input device. `Deck` and `CombatDeck` share controls between both views. `BattleFx` animates damage reported by the rules. `LootScreen` previews and collects the shared salvage receipt. Controls shares project input actions. District builds the current area and dresses the sewer sections. Kit handles vendor pivots and portraits. `SaveSlots` presents previews from `Saves`, which stores schema 1 JSON through Easy Save. `Screenshots` writes desktop PNGs and calls `CyberScreenshot.mm` for iOS Photos.
- `Rules/Benefits` and `Crew` handle plans and progression. Service product IDs, quest flags and learned effect IDs persist in schema 1. A companion site defines a destination, reward effect, conversation partner and optional return contact. A skill effect can specify a training parent. `Runtime/CrewScreens`, `Loadout` and `HollowMile` present the new systems and places.
- `Runtime/Credits` uses the existing class portraits. `Feedback` uses the same localized text for preview, clipboard and mail. `SmokeInfo` intercepts both exports during automated runs.
- `Runtime/Journal` resolves saved site and choice references. Keep existing choice order when extending a site. `Inspect` reads combat projections, `Kit` samples portrait poses and `Score` mixes original clips from `Resources/Sound`. Define boss thresholds in `phaseAt` and list concealed map cells in the door edge’s `hidden` array.
- `Tools/Sim` compiles the same rules and manifest with .NET 9. Policies follow an authored itinerary and choose builds, companions, rows, supplies, progression and combat. Paired seeds start at 1 with separate combat, patrol and check streams.

## Localization

English ships by default. Run `python3 Tools/locales.py > strings.tsv` to export source keys. Copy it to `Assets/Cyber/Resources/Locales/fr.txt` (create the folder and use the desired language code). Fill the second column in UTF-8, including the language’s own name in `@name`. Optional `@font` takes a Unity Resources font path without an extension. Keep tabs, spaces, literal `\n` and numbered placeholders intact. Fields can change order. Empty translations fall back to English.

Run `python3 Tools/locales.py --check Assets/Cyber/Resources/Locales/fr.txt` before building. Settings offers a language switch when another table is bundled. It refreshes the HUD and world signs. Check glyphs and text fit in the player.

Use `Phrase.F` for variable text and pass complete phrases to Portal or Kit.Sign. Keep commands, saves and simulator events in their canonical form. The exporter scans the listed source files and content fields. Extend it when adding new text sources.

## Reproduce

The [campaign audit](Tools/Sim/AUDIT.md) covers both chapters, all starting classes, seven policies, solo and recruited parties, and includes the [paired results](Tools/Sim/Balance.csv). Run a small silent comparison with `dotnet run --project Tools/Sim -- 10 audit class=Tech policy=budget,inexperienced build=split party=solo target=demo verify`. The original checks and player fixtures remain available below.

```sh
dotnet run --project Tools/Sim -- 100 demo test replay
dotnet run --no-build --project Tools/Sim -- 100 demo compare > Builds/comparison.csv
dotnet run --no-build --project Tools/Sim -- 100 demo fixed compare trace > Builds/fixed.csv 2> Builds/losses.jsonl
dotnet run --project Tools/Sim -- 100 demo alloc
dotnet run --project Tools/Sim -- 100 demo fixed
dotnet run --project Tools/Sim -- 50 trace > Builds/comparison.jsonl
dotnet run --project Tools/Sim -- 50 fixed trace > Builds/fixed.jsonl
dotnet run --project Tools/Sim -- 50 encounter
dotnet run --project Tools/Sim -- 50 dungeon
dotnet run --project Tools/Sim -- 1 test trace > Builds/traces.jsonl
```

Run `dotnet run --project Tools/Sim -- 100 demo detour test` to follow the west walk, rescue Sol, use the crew walk, open the staff room and equip its reward before finishing the demo. Add `replay` to generate alternate player fixtures. The mid-run restart then takes place inside the drained shortcut. Omit `detour` to regenerate the original route.

Default runs compare tank and nano to the first rescue. Add `demo` for the full two chapters, and `alloc` to measure managed allocations per run without trace output. Fixed gives both the same Tech start. Encounter stops after the first fight. Dungeon skips optional city stops. Test exercises focused assertions, solo classes, deliberate defeat and the crew available on that route. Replay exports seed 1 commands and expected events. Standalone `trace` includes revisions, actions, events and end state. With `compare trace`, stderr contains one JSON record per failed run with seed, commands, last decision, events and cause. Simulation measures policy outcomes only.

Each CSV cohort starts at seed 1. Compare losses alongside mean turns because failed runs end early. `fixed` gives tank, nano, balanced, gun-heavy and frugal the same Tech start. Class comparisons retain the class and move four extra points from Vitality to Reflexes. The `gear` column identifies the variant.

- Fighter pairs the solo route with one recruit at a time. Turns include the recruiting detour.
- Medic compares the starting kit with weapon overrides. `refill` keeps the starting kit and buys six rounds after the rescue.
- Caster compares BurnRate revisions. `spark3-guard` uses v3 and defends when the target winds up and the caster lacks energy to fire.
- Route totals include attacks made with empty guns, supplies used, credits spent and left, and incapacitations. Encounter rows cover only the fights reached.

For the local Mac smoke build, close the editor and run Unity with `-batchmode -quit -disableAudio -projectPath "$PWD" -executeMethod Cyber.LocalBuild.Smoke`. Run the resulting executable with `CYBER_CAPTURE="$PWD/Builds"` and `-disableAudio`, then again with the same environment plus `CYBER_RESUME=1`. The second process checks device settings and the saved snapshot and compares events before exercising defeat and recruitment. To check rescue persistence, use full demo replay fixtures and launch twice with `CYBER_RESCUE=save` then `CYBER_RESCUE=resume`. Optionally put a 0.8.20 diverted Cold Storage checkpoint in `previous.json` in the capture folder to test the upgrade. For a muted check of area music, combat transitions, boss warning levels, positional routing and both endings, use the full `demo test replay` fixtures and set `CYBER_REVIEW=1`. Alternatively set `CYBER_INPUT` to `touch`, `pad` or `keyboard` to drive the UI. Input routes check the live mix under mute and play at 130% text with high contrast and reduced motion. Automated runs use isolated slots and preferences. Player screenshot tests write under `CYBER_CAPTURE/Pictures/Terms of Survival`. The smoke harness is excluded from ordinary builds.

For a short layout review, use the same demo fixtures including `crew.txt` with `CYBER_UI=1` and `CYBER_INPUT=touch`, `pad` or `keyboard`. This captures both HUD modes, the map, the free route, the guide, shop and pack comparisons, and a four-person encounter at 130% text and high contrast. Run each size in a fresh capture folder. The layout replay does not write campaign checkpoints.

For trailer footage, use the same replay files with `CYBER_CAPTURE` and `CYBER_TRAILER=1` on the muted Mac QA player at 1920 × 1080. `SmokeTrailer` records selected shots under `frames/` as numbered JPEGs at 30 fps and checks the replay against the simulator. Use a fresh capture folder for each take.

### Local profiling

After generating the replay above, set `CYBER_CAPTURE="$PWD/Builds"` and `CYBER_PROFILE=1` on the muted smoke player. `Runtime/SmokeProfile` checks seed 1 against the simulator before writing `profile.txt` and `profile.csv`. Profile runs use their own autosave prefix. Use `CYBER_PROFILE_FPS=30` or `60` to override the target for one run. Compare repeated fresh launches on the same device, quality, cap and resolution.

For a sustained check, add `CYBER_PROFILE_BOTH=1` to the profile run. The player repeats the route at 30 then 60 FPS and writes `profile-30` and `profile-60` CSV and text files. Each view samples five seconds at the target rate, taking longer if frames fall behind. The second pass starts warm. On iOS the CSV records the OS thermal category. The test stops at serious or critical pressure.

- Standard exploration, combat and boss rows sample 90 frame intervals per view. They include frame pacing.
- HUD rows time 24 synchronous redraws. Actions and travel time command handling including scene changes. Each travel row is a single observation. The city row times the return after rescue, excluding the sponsored screen.
- Memory columns sample Unity allocated and managed memory in MiB. Neither measures total device memory or allocation rate.

In three fresh 1280 × 720 Mac runs per build at 60 FPS, median city return fell from 18.17 to 3.11 ms. First sewer entry rose from 24.51 to 27.13 ms. The median of the peak Unity memory samples rose from 251.93 to 253.24 MiB. These seed 1 measurements cover command handling and exclude the time spent displaying the transfer screen.

### 0.8.29 checkpoint and device checks

A muted Mac QA run restarted on the rescue result, continued to chapter two and upgraded a diverted 0.8.20 Cold Storage save. A separate 844 × 390 synthetic touch run covered both chapters and cancelled a new run without losing the previous autosave. The 1280 × 800 simulated gamepad route passed on 0.8.28.

Each device matched the same 210 commands and 274 events in one 0.8.29 detour replay. Values below are milliseconds. The last column is the highest 95th percentile frame interval among sampled exploration, combat and boss views. Area entries measure command handling once each, excluding the transfer screen.

| Device | Target FPS | First sewer entry | City return | Highest view p95 |
|---|---:|---:|---:|---:|
| Mac | 60 | 23.7 | 5.6 | 17.5 |
| iPhone 14 Pro Max | 30 | 45.9 | 28.5 | 33.7 |
| iPad Pro 12.9-inch, fifth generation | 30 | 48.1 | 18.1 | 33.9 |

Thermal readings stayed nominal during the two 78-second mobile runs. Longer sessions, touch comfort, Windows and physical Steam Deck testing remain open.

**iPhone and iPad QA** — With the editor closed, add `-buildTarget iOS` and replace the smoke entry point with `Cyber.LocalBuild.IPhone`. Open `Builds/iOS/QA-0.8.29/Unity-iPhone.xcodeproj`. Under the Unity-iPhone target’s **Signing & Capabilities**, enable automatic signing, choose the development team and check that `games.deege.cyber.qa` shows a managed profile. Install on the paired device.

Copy `commands.txt` and `expected.txt` into the app’s `Documents/QA`. Launch with `CYBER_CAPTURE=1` and either `CYBER_PROFILE=1` or `CYBER_INPUT=touch`. The latter injects Input System events and writes captures inside QA without accessing Photos. Keep the device unlocked and the app in the foreground. Check for a fresh `profile.txt` or `input.txt` in the same folder. Exceptions write `error.txt`. Use `-buildTarget StandaloneOSX` when switching back to Mac.
