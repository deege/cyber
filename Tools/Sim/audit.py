"""Run the paired demo study from the repo root. Only the compiled rules host is executed."""
import argparse
import csv
import gzip
import shutil
import subprocess
import sys
import tempfile
from collections import defaultdict
from itertools import zip_longest
from pathlib import Path
from statistics import mean

# Each row uses the same seed interval for every combination of its factors.
STUDIES = {
    "opening": "8 audit target=opening build=every",
    "allocations": "32 audit seed=501 build=every party=solo policy=budget",
    "triage": "32 audit seed=501 class=Tech build=every party=solo policy=budget cue=wounded",
    "main": "40 audit party=auto,solo build=Vitality,Reflexes,split,Tech",
    "rescue": "16 audit target=rescue build=split party=solo,crew route=east,release verify",
    "routes": "18 audit policy=balanced,budget,cautious,inexperienced party=auto,solo,late,crew route=all build=split",
    "formation": "24 audit party=crew,reverse build=split front=1,2,3,4 policy=balanced,cautious,budget",
    "recruit": "40 audit party=solo,Ivy,Hex,Sol,Rue,Ada build=split policy=budget,inexperienced",
    "salvage": "40 audit party=solo,auto build=split policy=budget,inexperienced loot=all",
    "supplies": "100 audit party=solo policy=inexperienced build=Vitality,Reflexes,split,Tech cue=all",
    "omit": "24 audit party=auto,solo build=split policy=balanced,nano without=all",
    "probe": "12 audit party=auto,solo build=split policy=balanced,nano,cautious",
    "stress": "3 audit seed=2201 build=split party=crew,reverse,late front=all route=all",
    "holdout": "320 audit seed=1001 build=Vitality,Reflexes,split,Tech party=solo,auto",
    "roster": "24 audit seed=741 party=Hex,early,reverse build=split policy=budget,inexperienced,balanced front=2",
}


def compress(path):
    with path.open("rb") as src, gzip.open(str(path)+".gz", "xb") as dest:
        shutil.copyfileobj(src, dest)
    path.unlink()


def grouped(rows, keys):
    groups = defaultdict(list)
    for row in rows:
        groups[tuple(row[key] for key in keys)].append(row)
    return sorted(groups.items())


def averages(rows, keys):
    return [round(mean(int(row[key]) for row in rows), 2) for key in keys]


def summarize(name, path, output):
    metrics = ("taken dealt healed energy ammo dryAttacks dryTurns lowNETurns noPatchTurns "
               "gross life purchases coverage credits rows bossStrikes shortSpace shortFunds").split()
    dimensions = {
        "opening": ["class"], "allocations": ["class"], "triage": ["class cue"],
        "main": ["party policy", "party class", "party build", "seed", "party class policy build"],
        "rescue": ["party route"], "routes": ["party route"], "formation": ["policy front party"],
        "recruit": ["policy party"], "salvage": ["policy party loot"], "supplies": ["class cue"],
        "omit": ["party policy without"], "probe": ["party policy"],
        "stress": ["party"], "holdout": ["party class", "seed"], "roster": ["policy party"]
    }
    with path.open() as src:
        rows = list(csv.DictReader(src))
    if name == "opening":
        output.writerow(["content", "rules", "study", "group", "values", "runs", "alive", "complete",
                         "survivalPct", "completionPct", "meanFinishTurns", *metrics])
    for group in dimensions[name]:
        for values, sample in grouped(rows, group.split()):
            wins = [r for r in sample if r["complete"] == "1"]
            alive = sum(int(r["alive"]) for r in sample)
            rates = [round(100*n/len(sample), 2) for n in (alive, len(wins))]
            output.writerow([rows[0]["content"], rows[0]["rules"], name, group, " ".join(values),
                             len(sample), alive, len(wins), *rates, *(averages(wins, ["turns"]) if wins else [""]),
                             *averages(sample, metrics)])


def decisions(folder):
    """Keep the same first use paired with its legal alternative, including immediate enemy responses."""
    pairs = defaultdict(list)
    with gzip.open(folder/"probes.csv.gz", "rt") as src:
        rows = csv.DictReader(src)
        keys = rows.fieldnames[:rows.fieldnames.index("action")]
        for used in rows:
            other = next(rows, None)
            if not other or any(used[k] != other[k] for k in keys) or other["action"] not in ("attack", "defend"):
                raise ValueError("Unpaired ability probe")
            pairs[used["ability"], other["action"]].append((used, other))
    metrics = "dealt taken healed energy ammo strikes".split()
    with (folder/"decisions.csv").open("x") as dest:
        output = csv.writer(dest, lineterminator="\n")
        output.writerow(["ability", "alternative", "pairs", *metrics, *["alternative_"+k for k in metrics]])
        for key, sample in sorted(pairs.items()):
            used, other = zip(*sample)
            output.writerow([*key, len(sample), *averages(used, metrics), *averages(other, metrics)])


def study(dll, folder, verify, player):
    folder.mkdir(parents=True, exist_ok=False)
    with (folder/"summary.csv").open("w") as dest:
        summary = csv.writer(dest, lineterminator="\n")
        for name, command in STUDIES.items():
            print(name, command, flush=True)
            path = folder/(name+".csv")
            extra = ["verify"] if verify and "verify" not in command else []
            if player:
                extra.append(f"player={player}")
            if name == "main":
                extra.append(f"retries={folder/'retries.csv'}")
            if name in ("main", "probe"):
                key = "battles" if name == "main" else "probes"
                detail = folder/(key+".csv")
                extra.append(f"{key}={detail}")
            with path.open("w") as out:
                subprocess.run(["dotnet", dll, *command.split(), *extra], stdout=out, check=True)
            summarize(name, path, summary)
            compress(path)
            if name in ("main", "probe"):
                compress(detail)
    decisions(folder)


def baseline(root):
    """Use the original combat and inventory rules with the same policies and checkpoint assertions."""
    sim = Path("Tools/Sim")
    cyber = Path("Assets/Cyber")
    files = [sim/"Cyber.csproj", *sim.glob("*.cs"), *(cyber/"Rules").glob("*.cs"), cyber/"Resources/base.json"]
    for src in files:
        out = root/src
        out.parent.mkdir(parents=True, exist_ok=True)
        if src.name in ("Game.cs", "Combat.cs", "DemoChecks.cs"):
            out.write_bytes(subprocess.check_output(["git", "show", "2f4639f:"+src.as_posix()]))
        else:
            shutil.copyfile(src, out)
    subprocess.run(["dotnet", "build", root/sim, "--source", root/sim, "-p:UseSharedCompilation=false"], check=True)
    return root/sim/"bin/Debug/net9.0/Cyber.dll"


def compare(before, after):
    """Require identical run keys, including seeds, before comparing aggregate results."""
    keys = "content seed class policy build party front route target without loot cue".split()
    for study_name in STUDIES:
        filename = study_name+".csv.gz"
        changed = 0
        with gzip.open(before/filename, "rt") as left, gzip.open(after/filename, "rt") as right:
            for a, b in zip_longest(csv.DictReader(left), csv.DictReader(right)):
                if not a or not b or any(a[k] != b[k] for k in keys):
                    raise ValueError(f"Unpaired runs in {study_name}")
                changed += a["complete"] != b["complete"]
        print(f"{study_name}: {changed} changed outcomes", file=sys.stderr)
    fields = "study group values runs".split()
    metrics = ("complete completionPct meanFinishTurns dealt taken healed energy ammo dryAttacks gross life "
               "purchases coverage credits rows bossStrikes shortSpace").split()
    output = csv.writer(sys.stdout, lineterminator="\n")
    output.writerow(fields+[key+phase for key in metrics for phase in ("Before", "After")])
    with (before/"summary.csv").open() as left, (after/"summary.csv").open() as right:
        for a, b in zip_longest(csv.DictReader(left), csv.DictReader(right)):
            if not a or not b or any(a[k] != b[k] for k in fields):
                raise ValueError("Mismatched cohorts")
            if b["group"] not in ("party class policy build", "seed"):  # Detailed results stay in each summary.
                output.writerow([b[k] for k in fields]+[r[k] for k in metrics for r in (a, b)])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path, help="New study directory or completed study with --compare")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--baseline", action="store_true", help="Run the 1.17 gameplay rules from 2f4639f")
    mode.add_argument("--compare", type=Path, metavar="BASELINE", help="Compare two completed studies on stdout")
    parser.add_argument("--verify", action="store_true", help="Replay all runs with area checkpoint reloads")
    parser.add_argument("--player", type=Path, help="Also replay through a matching local Mono Assembly-CSharp.dll")
    args = parser.parse_args()
    if args.compare:
        compare(args.compare, args.folder)
    elif args.baseline:
        with tempfile.TemporaryDirectory() as scratch:
            study(baseline(Path(scratch)), args.folder, args.verify, args.player)
    else:
        study("Tools/Sim/bin/Debug/net9.0/Cyber.dll", args.folder, args.verify, args.player)
