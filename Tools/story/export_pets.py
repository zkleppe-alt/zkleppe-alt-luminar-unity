"""
Reads the browser game's companions (3dlumi/src/data/systems.json: PETS, PET_TREE, PET_CMD, PET_EVOLVE_LV, read only) and
writes Assets/Luminar/Resources/Story/pets.json for Unity (LuminarCompanion): each line's three forms and their bonuses,
its command, and its skill tree.

Usage:  python3 export_pets.py [path/to/3dlumi]      (default: ../../../zkleppe-alt/3dlumi, then ~/3dlumi)
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Luminar", "Resources", "Story", "pets.json")

def find_repo():
    cands = sys.argv[1:] + [os.path.join(HERE, "..", "..", "..", "zkleppe-alt", "3dlumi"), os.path.expanduser("~/3dlumi"), os.path.join(HERE, "..", "..", "..", "3dlumi")]
    for c in cands:
        if os.path.exists(os.path.join(c, "src", "data", "systems.json")): return c
    sys.exit("Can't find the browser repo (3dlumi). Pass its path: python3 export_pets.py /path/to/3dlumi")

repo = find_repo()
S = json.load(open(os.path.join(repo, "src", "data", "systems.json"), encoding="utf-8"))
lines = []
for key, L in S["PETS"].items():
    T = S["PET_TREE"].get(key, {})
    C = S["PET_CMD"].get(key, {})
    forms = [dict(name=f["name"], bonus=f.get("bonus", {}), ability=f.get("ability", ""), abilityName=f.get("abilityName", ""), abilityDesc=f.get("abilityDesc", "")) for f in L["forms"]]
    nodes = [dict(id=n["id"], tier=n["tier"], name=n["name"], cost=n["cost"], desc=n["desc"], bonus=n.get("bonus", {})) for n in T.get("nodes", [])]
    lines.append(dict(key=key, name=L["name"], focus=L.get("focus", ""), desc=L.get("desc", ""), starter=key in S.get("STARTER_PETS", ["faithful", "grace", "steadfast"]),
                      forms=forms, cmd=dict(name=C.get("name", ""), cd=C.get("cd", 20)),
                      tree=dict(key=key, name=T.get("name", ""), color=T.get("color", "#ffffff"), style=T.get("style", ""), nodes=nodes)))
os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump(dict(source="3dlumi src/data/systems.json PETS, PET_TREE, PET_CMD", evolve=S.get("PET_EVOLVE_LV", [0, 6, 12]), lines=lines),
          open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("pets.json:", ", ".join(f'{l["key"]} ({" > ".join(f["name"] for f in l["forms"])}, {len(l["tree"]["nodes"])} skills)' for l in lines))
