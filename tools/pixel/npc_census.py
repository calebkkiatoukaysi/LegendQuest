"""
Lists the townsfolk the game hides today because they have no ChatGPT sprite yet, straight from the room
files, so the sprite jobs for them can't drift from the rooms.

    python tools/pixel/npc_census.py          # prints the list
    python tools/pixel/npc_census.py --check  # prints the counts and checks the basic facts

An NPC is hidden when it isn't a creature or cast, has no badge, no talk and no dialogue script, and has no
sheet in Content/People/v2/people.json under its own id (the same rules as ExploreScreen.Extra and
PeopleArt.Resolve). Each hidden id is listed once, with every room it stands in.

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import glob
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
ZONES = os.path.join(ROOT, "Content", "Zones")
PEOPLE = os.path.join(ROOT, "Content", "People", "v2", "people.json")
PEOPLE_ART = os.path.join(ROOT, "Characters", "People", "PeopleArt.cs")
DIALOGUE = os.path.join(ROOT, "Dialogue")

# The new strollers added to the room files for the towns (the rest of the census was already hidden).
STROLLERS = ("milkmaid", "town-crier", "guild-student", "lamp-lighter", "fish-porter", "oyster-seller",
             "water-carrier", "shepherd")


def read_npc(line):
    """One `npc <id> = x y · key value · ...` line as a dict of its fields."""
    first, *rest = line.split(" · ")
    head, _, where = first.partition(" = ")
    npc = dict(id=head.split()[1], at=where.strip())
    for seg in rest:
        key, _, value = seg.strip().partition(" ")
        npc[key] = value.strip().strip('"')
    return npc


def zone_npcs():
    """(zone, room name, npc) for every npc line in the room files, in file order."""
    out = []
    for path in sorted(glob.glob(os.path.join(ZONES, "*.txt"))):
        zone = os.path.splitext(os.path.basename(path))[0]
        place, room = zone, None
        with open(path, encoding="utf-8") as f:
            for line in f:
                line = line.rstrip("\n")
                if line.startswith("[room "):
                    room = line[len("[room "):-1]
                elif line.startswith("name = "):
                    # The zone's shown name, then each room's, right under their headers.
                    name = line[len("name = "):]
                    if room is None:
                        place = name
                    else:
                        room = name if name == place else f"{name} ({place})"
                elif line.startswith("npc "):
                    out.append((zone, room or place, read_npc(line)))
    return out


def sheets():
    with open(PEOPLE, encoding="utf-8") as f:
        return set(json.load(f)["sheets"])


def aliases():
    """PeopleArt.Aliases, read from the C# so the two can't disagree."""
    with open(PEOPLE_ART, encoding="utf-8") as f:
        text = f.read()
    table = re.search(r"Aliases = new\(.*?\{(.*?)\};", text, re.S)
    return dict(re.findall(r'\["([^"]+)"\]\s*=\s*"([^"]+)"', table.group(1))) if table else {}


def has_sheet(npc_id, have, alias):
    """PeopleArt.Resolve for a plain id: its own sheet, its alias's, or the part before a dot."""
    return npc_id in have or alias.get(npc_id) in have or npc_id.split(".")[0] in have


def dialogue_ids():
    """Everyone a dialogue script is with (`With = "..."` in Dialogue/)."""
    ids = set()
    for path in glob.glob(os.path.join(DIALOGUE, "**", "*.cs"), recursive=True):
        with open(path, encoding="utf-8") as f:
            ids.update(re.findall(r'With = "([^"]+)"', f.read()))
    return ids


def hidden(npc, talks):
    """ExploreScreen.Extra: a plain passer-by with no conversation."""
    if any(k in npc for k in ("creature", "cast", "badge", "talk")):
        return False
    return npc["id"] not in talks


def census():
    """Each hidden id once: id, name, rooms, say lines, and whether it moves anywhere."""
    have, alias, talks = sheets(), aliases(), dialogue_ids()
    people = {}
    for zone, room, npc in zone_npcs():
        if not hidden(npc, talks) or has_sheet(npc["id"], have, alias):
            continue
        p = people.setdefault(npc["id"], dict(id=npc["id"], name=npc.get("name", ""), rooms=[], says=[],
                                              moves=False))
        if room not in p["rooms"]:
            p["rooms"].append(room)
        for line in npc.get("say", "").split("|") if npc.get("say") else []:
            if line not in p["says"]:
                p["says"].append(line)
        p["moves"] = p["moves"] or "wander" in npc or "patrol" in npc
    return list(people.values())


def check():
    found = census()
    by_id = {p["id"]: p for p in found}
    rows = sum(1 for _, _, n in zone_npcs() if n["id"] in by_id)
    movers = sum(1 for p in found if p["moves"])
    print(f"{len(found)} hidden ids ({rows} npc lines): {movers} move, {len(found) - movers} stand")
    assert len(by_id) == len(found), "an id is listed twice"
    # 86 people were hidden before the strollers; this number only moves when the room files change.
    assert len(found) - len(STROLLERS) == 86, f"{len(found) - len(STROLLERS)} hidden ids besides the strollers"
    for s in STROLLERS:
        assert s in by_id and by_id[s]["moves"], f"{s} should be listed and wander"
    assert sum(1 for s in STROLLERS if "Questeria" in " ".join(by_id[s]["rooms"])) == 4
    # An id in two rooms is one person: sailor-a stands on the docks and in the Gull's Wager.
    rooms_of = {}
    for _, room, n in zone_npcs():
        rooms_of.setdefault(n["id"], set()).add(room)
    for p in found:
        assert set(p["rooms"]) == rooms_of[p["id"]], f"{p['id']} is missing a room"
    assert len(by_id["sailor-a"]["rooms"]) == 2, "sailor-a should be one id in two rooms"
    # A mover anywhere is a mover: the porter walks in one room and stands in another.
    assert by_id["porter"]["moves"], "porter wanders somewhere, so it should be a mover"
    # Anyone with a sheet of their own isn't listed.
    assert "tomas" not in by_id and "carter" not in by_id
    print("ok")
    return 0


def main(argv):
    if "--check" in argv:
        return check()
    for p in census():
        print(f"{p['id']:22} {'moves ' if p['moves'] else 'stands'} {p['name']:28} {', '.join(p['rooms'])}")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
