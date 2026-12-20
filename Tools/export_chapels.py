"""Read-only exporter: pulls chapel floor data out of a 3dlumi checkout into
Unity-friendly JSON. It never writes inside the browser repo.

usage: python3 Tools/export_chapels.py /path/to/3dlumi
"""
import json, sys, pathlib

src = pathlib.Path(sys.argv[1]) / "src/data/built/head.js"
out_dir = pathlib.Path(__file__).resolve().parent.parent / "Assets/Luminar/Data"
text = src.read_text(encoding="utf-8")
start = text.index("const CHAPELS=") + len("const CHAPELS=")
chapels, _ = json.JSONDecoder().raw_decode(text, start)

floors = []
for key in sorted(chapels, key=int):
    c = chapels[key]
    for i, f in enumerate(c["floors"]):
        floors.append({
            "chapel": int(key), "town": c["td"]["name"], "floor": i, "type": f["type"],
            "width": len(f["grid"][0]), "height": len(f["grid"]),
            # one string per row: JsonUtility can't read nested int arrays
            "rows": [",".join(str(v) for v in row) for row in f["grid"]],
            "arrive": f["arrive"],
            "demons": [{"x": d["x"], "y": d["y"], "hp": d["hp"], "level": d["level"],
                        "boss": d["boss"], "name": d["name"] or ""} for d in f["demons"]],
            "chests": [{"x": ch["x"], "y": ch["y"]} for ch in f["chests"]],
        })
(out_dir / "chapel_floors.json").write_text(json.dumps({"floors": floors}, separators=(",", ":")), encoding="utf-8")
print(f"{len(chapels)} chapels, {len(floors)} floors -> {out_dir/'chapel_floors.json'}")
