"""Reachability pruning of Civ14 prototypes for the medieval build.

Usage: python3 prune.py <repo> [--apply]

Roots:
  * every prototype outside Resources/Prototypes/Civ14 (stock SS14 + _Medieval + maps/presets),
  * Civ14 construction recipes whose agemin <= MAX_AGE,
  * prototype ids that appear in the remaining map files, C# string literals,
    guidebook XML and locale files.
Everything reachable from a root through an id mention is kept.
Civ14 prototypes of the PRUNABLE types that are not reachable are deleted.
"""
import collections
import glob
import os
import re
import sys

MAX_AGE = 2
PRUNABLE = {
    "entity", "construction", "constructionGraph", "job", "startingGear",
    "playTimeTracker", "jobIcon", "factionIcon", "roleLoadout", "loadoutGroup",
    "loadout", "latheRecipe", "latheRecipePack", "entityLootTable",
}

repo = sys.argv[1]
apply = "--apply" in sys.argv
os.chdir(repo)

TOK = re.compile(r"[A-Za-z_][A-Za-z0-9_\-]*")
HEAD = re.compile(r"(?m)^- ")


class Block:
    __slots__ = ("file", "start", "end", "text", "type", "id", "civ", "age")


def split_blocks(text):
    """Split a prototype file into top-level '- ' list items, keeping leading comments/blank lines
    attached to the following block."""
    starts = [m.start() for m in HEAD.finditer(text)]
    if not starts:
        return [], text
    pre = text[: starts[0]]
    pieces = []
    for i, s in enumerate(starts):
        e = starts[i + 1] if i + 1 < len(starts) else len(text)
        pieces.append((s, e))
    return pieces, pre


blocks = []
by_id = collections.defaultdict(list)
files = {}
for f in glob.glob("Resources/Prototypes/**/*.yml", recursive=True):
    raw = open(f, "rb").read()
    bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode("utf-8-sig")
    files[f] = (bom, text)
    pieces, _ = split_blocks(text)
    for s, e in pieces:
        t = text[s:e]
        m = re.search(r"(?m)^(?:- |  )type: *(\w+)", t)
        mi = re.search(r"(?m)^(?:- |  )id: *(\S+)", t)
        b = Block()
        b.file, b.start, b.end, b.text = f, s, e, t
        b.type = m.group(1) if m else None
        b.id = mi.group(1).strip("\"'") if mi else None
        b.civ = f.startswith("Resources/Prototypes/Civ14/")
        ma = re.search(r"(?m)^\s+agemin: *(\d+)", t)
        b.age = int(ma.group(1)) if ma else None
        blocks.append(b)
        if b.id:
            by_id[b.id].append(b)

ids = set(by_id)


def refs(text):
    return {t for t in TOK.findall(text) if t in ids}


roots = set()
root_blocks = []
for b in blocks:
    if b.civ and b.type == "department":
        continue  # kept later only if one of its roles survives
    if not b.civ or b.type not in PRUNABLE:
        root_blocks.append(b)
    elif b.type == "construction" and b.age is not None and b.age <= MAX_AGE:
        root_blocks.append(b)
    elif b.type == "construction" and b.age is None:
        # No agemin: stock default is 8, hidden. Treat as unreachable.
        pass

# External roots.
ext_files = ["Resources/Maps/civ/nomads_classic.yml", "Resources/Maps/civ/tdm/camp.yml"]
ext_files += glob.glob("Content.*/**/*.cs", recursive=True)
ext_files += glob.glob("Resources/ServerInfo/**/*.xml", recursive=True)
ext_files += glob.glob("Resources/Maps/**/*.yml", recursive=True)
for f in ext_files:
    try:
        t = open(f, encoding="utf-8-sig", errors="replace").read()
    except IsADirectoryError:
        continue
    if f.endswith(".cs"):
        lits = re.findall(r'"([A-Za-z_][A-Za-z0-9_\-]*)"', t)
        roots.update(x for x in lits if x in ids)
    elif f.endswith(".xml"):
        roots.update(x for x in re.findall(r'Entity="([^"]+)"', t) if x in ids)
    else:
        roots.update(x for x in re.findall(r"proto: *(\S+)", t) if x in ids)

MODERN_FILE = re.compile(r"Guns/|Explosives/|webbings\.yml|Markers/(jobs|valley_areas|grace_wall|capturable_areas)\.yml|decorative_machines\.yml|filled_crates\.yml|cigarettes\.yml|wall_flags\.yml")
MODERN_ID = re.compile(r"^(MobScavenger|SpawnPoint(Blugoslavia|German|Gulag\w*|Insurgents|Soviet\w*|US|UnitedNations)|CrateMilitary\w*|Crate\w*Ammo|LocalTeleport\w*Insurgents|\w*Barbedwire\w*|MaterialBarbwire\w*|Syrette\w*|\w*Sulfanilamide)$")

def reach(extra):
    keep = set()
    seen = set()
    queue = collections.deque()
    for b in root_blocks:
        keep.add(id(b))
        queue.extend(refs(b.text))
    queue.extend(roots)
    queue.extend(extra)
    while queue:
        x = queue.popleft()
        if x in seen:
            continue
        seen.add(x)
        for b in by_id.get(x, []):
            keep.add(id(b))
            queue.extend(refs(b.text) - seen)
            if b.type == "job" and ("Job" + x) in ids:
                queue.append("Job" + x)  # role loadouts are found by naming convention
    return keep, seen

extra = set()
while True:
    keep_blocks, seen = reach(extra)
    dropped_graph_text = " ".join(b.text for b in blocks if b.civ and b.type == "constructionGraph" and id(b) not in keep_blocks)
    graph_targets = set(re.findall(r"entity: *(\S+)", dropped_graph_text))
    new_extra = set()
    for b in blocks:
        if not (b.civ and b.type == "entity" and b.id and b.id not in seen):
            continue
        modern = MODERN_FILE.search(b.file) or MODERN_ID.match(b.id) or b.id in graph_targets \
            or b.file.endswith("Roles/Jobs/jobgroups.yml")
        if not modern:
            new_extra.add(b.id)
    if new_extra <= extra:
        break
    extra |= new_extra

for b in blocks:
    if b.civ and b.type == "department":
        roles = set(re.findall(r"(?m)^\s+- (\S+)\s*$", b.text))
        if roles & seen:
            keep_blocks.add(id(b))
PRUNABLE.add("department")

drop = [b for b in blocks if b.civ and b.type in PRUNABLE and id(b) not in keep_blocks and b.id not in seen]
drop_ids = {b.id for b in drop}
cnt = collections.Counter(b.type for b in drop)
total = collections.Counter(b.type for b in blocks if b.civ and b.type in PRUNABLE)
for t in sorted(total):
    print(f"{t:20} drop {cnt.get(t,0):5} / {total[t]}")

if "--list" in sys.argv:
    for b in sorted(drop, key=lambda b: (b.type, b.id)):
        print(b.type, b.id, b.file)

# Dangling: kept blocks that mention a dropped id.
dangling = collections.defaultdict(set)
for b in blocks:
    if b.id in drop_ids and b in drop:
        continue
    if b in drop:
        continue
    for r in refs(b.text) & drop_ids:
        if not by_id[r] or all(x in drop for x in by_id[r]):
            dangling[(b.file, b.type, b.id)].add(r)
print("dangling refs in kept blocks:", len(dangling))
for k, v in sorted(dangling.items())[:80]:
    print("  ", k, sorted(v)[:8], "..." if len(v) > 8 else "")

if apply:
    per_file = collections.defaultdict(list)
    for b in drop:
        per_file[b.file].append((b.start, b.end))
    strip = re.compile(r"(?m)^[ \t]+- (" + "|".join(map(re.escape, sorted(drop_ids, key=len, reverse=True))) + r")[ \t]*(#.*)?\n")
    for f in list(files):
        if f not in per_file and f.startswith("Resources/Prototypes/"):
            per_file[f] = []
    for f, spans in per_file.items():
        bom, text = files[f]
        out, pos = [], 0
        for s, e in sorted(spans):
            out.append(text[pos:s])
            pos = e
        out.append(text[pos:])
        new = "".join(out)
        new = strip.sub("", new)
        if not re.search(r"(?m)^- ", new):
            os.remove(f)
            continue
        new = re.sub(r"\n{3,}", "\n\n", new).rstrip() + "\n"
        if new != files[f][1]:
            open(f, "w", encoding="utf-8-sig" if bom else "utf-8").write(new)
    open("/tmp/dropped_ids.txt", "w").write("\n".join(sorted(drop_ids)) + "\n")
    print("applied; files touched:", len(per_file))
