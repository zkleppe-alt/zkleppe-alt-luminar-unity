"""
Reads the browser game's skill tree (3dlumi/src/data/systems.json: SKILL_TREE, read only) and writes
Assets/Luminar/Resources/Story/skills.json for Unity's menu (LuminarSkills): three ways of the knight, ten skills each.

Usage:  python3 export_skills.py [path/to/3dlumi]      (default: ../../../zkleppe-alt/3dlumi, then ~/3dlumi)
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Luminar", "Resources", "Story", "skills.json")

def find_repo():
    cands = sys.argv[1:] + [os.path.join(HERE, "..", "..", "..", "zkleppe-alt", "3dlumi"), os.path.expanduser("~/3dlumi"), os.path.join(HERE, "..", "..", "..", "3dlumi")]
    for c in cands:
        if os.path.exists(os.path.join(c, "src", "data", "systems.json")): return c
    sys.exit("Can't find the browser repo (3dlumi). Pass its path: python3 export_skills.py /path/to/3dlumi")

repo = find_repo()
sysdata = json.load(open(os.path.join(repo, "src", "data", "systems.json"), encoding="utf-8"))
branches = []
for key, b in sysdata["SKILL_TREE"].items():
    nodes = []
    for n in b["nodes"]:
        node = dict(id=n["id"], tier=n["tier"], name=n["name"], cost=n["cost"], desc=n["desc"], bonus=n.get("bonus", {}))
        nodes.append(node)
    branches.append(dict(key=key, name=b["name"], color=b.get("color", "#ffffff"), style=b.get("style", ""), nodes=nodes))
os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump(dict(source="3dlumi src/data/systems.json SKILL_TREE", branches=branches), open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("skills.json:", ", ".join(f'{b["key"]} ({len(b["nodes"])})' for b in branches))
