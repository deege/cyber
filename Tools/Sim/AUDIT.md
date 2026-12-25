# Terms of Survival · Campaign audit

**Rules 1.17 → 1.18 · content 1.8.29 · 25 December 2026**

The [paired results](Balance.csv) cover 187,840 cases per version. No paired run changed from victory to defeat or vice versa. Studies overlap and include deliberate stops at the opening and rescue. Read each cohort separately.

## What changed

The main study used seeds 1–40, four classes, four starting allocations, seven policies and solo or policy-selected parties. Both versions finished **8,858 of 8,960** broadcasts (98.86%) across 116,371 encounters each. Seeds 2 and 34 had five losses each. Seed 20 had none. Every class finished all 1,120 recruited runs. Solo finishes out of 1,120 were Fighter 1,120, Medic 1,120, Caster 1,095 and Tech 1,043. Seeds 1001–1320 repeated the pattern with 35,840/35,840 recruited and 35,046/35,840 solo per version.

| Main study | Before | After |
|---|---:|---:|
| Crew fights where OR-9 landed a hit | 874 / 4,480 | 2,985 / 4,480 |
| Crew fights where the Trustee landed a hit | 363 / 4,480 | 1,354 / 4,480 |
| Mean crew turns to broadcast | 172.01 | 182.68 |
| Mean crew damage taken | 21.62 | 38.88 |
| Mean crew NE spent / rounds fired | 60.51 / 14.41 | 66.29 / 17.76 |
| Mean solo damage taken | 82.74 | 82.74 |
| Blocked refills, solo balanced Tech | 50 / 160 | 0 / 160 |

- **Bosses.** Balanced crews previously prevented every boss strike. With three or more conscious characters, Vestige discounts repeat hits on a boss to one-third damage each initiative round. The first hit, interrupts and phase warnings stay intact. Inspect shares the calculation. Applying this to pairs caused seven extra losses in 160 inexperienced Rue trials, so pairs are exempt.
- **Inventory.** Free supplies can overload a pack. Shops now accept weightless rounds at the listed price. Replacing a Third lung with an identical implant used to cost 8 HP after treatment. Swaps now check the final equipment once.
- **Supplies.** All 102 main losses were inexperienced solos. The Trustee caused 80, OR-9 caused 21 and a Claims aide caused one. In 98 cases a patch remained. Use item now names available patches at one-third protagonist HP, otherwise Ampoules below 2 NE. Both require a manual choice and cost an action.
- **Saves.** Both hosts validate decoded checkpoints in State. Invalid fixtures included conflicting gear, programs that were weapons, subscriptions in the pack and duplicate or unknown crew. Valid campaigns showed no such corruption. An archived 0.8.20 checkpoint reached the broadcast.

### Changing decisions on identical rules

On seeds 1–100, the inexperienced solo policy usually waits until below 10 HP. These experiments change when it uses available supplies. They cannot measure whether humans notice the button.

| Finishes per 400 | Default | Earlier patch | Low-NE Ampoule | Both |
|---|---:|---:|---:|---:|
| Tech | 201 | 348 | 266 | 386 |
| Caster | 348 | 400 | 374 | 400 |

**Checkpoint recovery.** With the same inputs through the last autosave, following both cues recovered 98 of 102 main losses. Switching to balanced combat decisions with those cues recovered all 102. No purchases, gear or attributes changed at reload. In the separate seed 506 example below, the first 183 commands matched. At command 184, the surviving Tech used a patch instead of attacking the Trustee.

For [1,127 paired decisions on 1.18](Decisions.csv), the harness replayed identical prefixes and compared the first use of each ability with a legal attack or Defend. Breach dealt 11.87 versus 9.40 over 144 pairs. Override dealt 9.78 versus 10.72 over 180, saved one bullet and avoided 0.43 immediate damage on average. Reboot restored 18.60 HP over 168 uses. **Whole routes** include subsequent decisions. Omitting Surge over 24 balanced solo Caster runs raised mean damage taken from 78.50 to 124.46.

## Routes, resources and formation

- All 47,040 solo openings across 210 allocations cleared the first fight without spending. Minimum HP was 27. One credit plus six gross minus one withheld left six. Budget solos finished 26,870/26,880 demos. Ten Tech allocations died on seed 506 with eight patches. Earlier treatment cleared all 6,720 Tech cases.
- 1,791/1,792 rescue attempts completed the U through Intake, Cold Storage, the Wash, Backwash and Outfall. OR-9 killed one solo Caster. Tests covered both Sol choices, late recruitment, rehire after reload, free return travel, diverted pumps, both flood solutions and side rooms. All 174 floor cells connected across played flag combinations. No missing triggers, command stalls or checkpoint drift appeared.
- Budget crews kept 133 cr from one starting credit, 148 gross and 16 Life™ withholding. Cautious crews averaged 75.85 cr left. All 160 split-build budget solos leaving remains behind still finished with one credit. Mean damage rose from 62.90 to 125.66.
- All 2,304 formation runs finished with 3,595 in-combat row moves. Cautious crews took 24.03 damage at 3/1 versus 32.87 at 4/0. Balanced and budget crews saw little separation.

## Remaining risks in priority order

1. **Solo Tech and Caster.** Inexperienced Tech with four points in Tech finished only 43/320 extra seeds. Solo Medics made empty-gun attacks in 454/1,120 main runs. Observe item use, Defend and targeting.
2. **Recruit incentives.** On 96 matched budget seeds/builds, adding Ivy after Hex raised total damage from 10.93 to 27.81, with similar final protagonist HP. Inexperienced parties improved from 103.04 to 87.45. Balanced crews still prevented Trustee strikes in 588/640 runs. Check understanding of group coverage before more tuning.
3. **Surplus supplies.** No recruited main run needed Recall. Watch whether people value insurance and find salvage. Navigation followed the field guide and local clues. Unaided discovery, controls, readability, sound, wall-clock pacing and Easy Save file operations still need player sessions.

## Reproduce from the repository root

```sh
dotnet build Tools/Sim --source Tools/Sim
dotnet run --no-build --project Tools/Sim -- 100 demo test
dotnet run --no-build --project Tools/Sim -- 100 demo detour test
dotnet run --no-build --project Tools/Sim -- 1 audit class=Tech policy=budget seed=506 build=0-0-0-0-0-4-0 party=solo cue=default,wounded trace verify
python3 Tools/Sim/audit.py Builds/Study/baseline --baseline --verify
python3 Tools/Sim/audit.py Builds/Study/revised --verify
python3 Tools/Sim/audit.py Builds/Study/revised --compare Builds/Study/baseline
```

Use fresh directories. The baseline compiles Game, Combat and their demo checks from local commit `2f4639f` with the current policies and snapshot validator. `verify` replays from registration and reloads at transfers and continuation. Add `previous=Builds/Pass29/QA/previous.json` to check the older fixture.

For independent parity, pass `--player PATH` to each study or `player=PATH` to a single audit. Each command list also ran through the matching compiled Game with the same base manifest. Events and final state matched. The baseline used the local 0.8.30 Mac demo’s `Contents/Resources/Data/Managed/Assembly-CSharp.dll`. Revised code compiled against cached player references. No Unity launch or audio.

Local evidence in `Builds/Audit0830/rules118/` includes both studies, the revised managed assembly, `seed506.jsonl` and new east and west replay fixtures. Use the matching crew fixture for each rules version. The existing 0.8.30 apps and QA evidence are unchanged.

The count before `audit` gives consecutive seeds per combination. Filters accept comma lists. See the [study definitions](audit.py).

| Option | Values |
|---|---|
| `target` | opening (solo first fight), rescue (Success), demo (broadcast) |
| `class`, `policy` | Fighter, Medic, Tech, Caster · tank, nano, balanced, aggressive, cautious, budget, inexperienced |
| `build` | Attribute name, split (two Reflexes and two Vitality), seven counts in sheet order, or every |
| `party`, `front` | auto, solo, crew (Ivy, Hex, Sol), reverse (Hex first), early (Hex, Ivy), late (Sol in town, Rue, Ada), or a single recruit name · 1–4 front slots, reset between fights |
| `route` | east, release, crew, rooms (includes Intake and Vault) |
| `loot`, `cue`, `without` | collect or leave · default, wounded, low, both · none, Breach, Reboot, Override, Surge, spark, shell, vent |

CSV goes to stdout. `trace` sends commands and events to stderr. `battles=FILE`, `probes=FILE` and `retries=FILE` create encounter, decision and checkpoint recovery details. Studies write compressed runs, survival and completion rates by cohort and seed in `summary.csv`, and isolated comparisons in `decisions.csv`.

Only finishers contribute to mean finish turns. Other means include losses. Healing counts active treatment, including filling newly earned capacity. Level growth and landing care are excluded. Dry and low-NE turns count decisions with an empty gun or under 2 NE. Action entries give name, uses and damage. Boss strikes include misses and evacuated rows. Hits count damaged victims.
