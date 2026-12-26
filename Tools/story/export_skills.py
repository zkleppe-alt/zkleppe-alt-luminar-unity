"""
Reads the browser game's skill tree (3dlumi/src/data/systems.json: SKILL_TREE, read only) and writes
Assets/Luminar/Resources/Story/skills.json for Unity's menu (LuminarSkills): three ways of the knight, with the wider trees of
skills_more.json (Zak, Dec 2026) grown on to them; and Web/skills/tree.js, the same for the phone.

Usage:  python3 export_skills.py [path/to/3dlumi]      (default: ../../../zkleppe-alt/3dlumi, then ~/3dlumi)
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Luminar", "Resources", "Story", "skills.json")

def find_repo():
    cands = [a for a in sys.argv[1:] if not a.startswith('--')] + [os.path.join(HERE, "..", "..", "..", "zkleppe-alt", "3dlumi"), os.path.expanduser("~/3dlumi"), os.path.join(HERE, "..", "..", "..", "3dlumi")]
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
# the wider trees: side lines that grow off each way's trunk, and a fourth way, the weapons'
MORE = json.load(open(os.path.join(HERE, "skills_more.json"), encoding="utf-8"))
for b in branches:
    for n in b["nodes"]: n.update(after="", line="", arm="", row=0, col=n["tier"])
    b["nodes"] += [dict(n, tier=n["col"]) for n in MORE["more"].get(b["key"], [])]
branches.append(dict(key="arms", nodes=[dict(n, tier=n["col"]) for n in MORE["more"]["arms"]], **MORE["arms"]))
NEXT = json.load(open(os.path.join(HERE, "skills_next.json"), encoding="utf-8"))["arms"]   # not in Unity yet, unless asked for
if "--unity" in sys.argv: branches[-1]["nodes"] += [dict(n, tier=n["col"]) for n in NEXT]
ids = [n["id"] for b in branches for n in b["nodes"]]; assert len(ids) == len(set(ids)); assert all(not n["after"] or n["after"] in ids for b in branches for n in b["nodes"])
for b in branches: assert len({(n["row"], n["col"]) for n in b["nodes"]}) == len(b["nodes"]), b["key"]
os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump(dict(source="3dlumi src/data/systems.json SKILL_TREE, and Tools/story/skills_more.json", branches=branches), open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("skills.json:", ", ".join(f'{b["key"]} ({len(b["nodes"])})' for b in branches))

# the phone's page draws the same trees
if "--unity" not in sys.argv: branches[-1]["nodes"] += [dict(n, tier=n["col"]) for n in NEXT]
ids = [n["id"] for b in branches for n in b["nodes"]]; assert len(ids) == len(set(ids))
open(os.path.join(HERE, "..", "..", "Web", "skills", "tree.js"), "w", encoding="utf-8").write("// written by Tools/story/export_skills.py\nwindow.SKILLS = " + json.dumps(branches, ensure_ascii=False) + ";\n")
print(len(ids), "skills,", sum(n["cost"] for b in branches for n in b["nodes"]), "points in all")
