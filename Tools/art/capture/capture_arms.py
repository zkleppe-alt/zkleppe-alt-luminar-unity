"""Capture the flag of Luminar (ARMS, V215) in every town's colours, from the browser game itself.

(was: Capture the browser game's knight exactly as it builds him (python3 Tools/art/capture/capture_knight.py [3dlumi path]).

The browser game (3dlumi) dresses its hero at run time: the Superhero body fitted to his rig (BODY3), then the Templar set
from the armour kit, every piece measured and fitted to that body (armor.js), the great helm rebuilt (knight.js V234), the
crest on the shield. Rather than re-write all of that, this runs the game headless in Chrome, freezes him at rest and
writes every visible mesh (skinned ones with their bones and weights, rigid ones in their joint's frame), the skeleton's
rest pose, the joints and the textures to Tools/art/capture/browser_knight.json; then knight_browser.py makes the Unity file.
Needs: Chrome (or Chromium) and `pip install playwright`. The 3dlumi repo is only read (a temporary page is put beside
its index.html and removed again).
"""
import asyncio, json, os, subprocess, sys, time, socket
from playwright.async_api import async_playwright

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SRC = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, "..", "zkleppe-alt", "3dlumi"))
CHROME = next((p for p in ("/usr/bin/google-chrome", "/usr/bin/chromium", "/usr/bin/chromium-browser") if os.path.exists(p)), None)

# the game is one closure: a copy of the page hands its parts out at the end of it
s = open(os.path.join(SRC, "index.html"), encoding="utf-8").read()
i = s.find("const ARMOR="); end = s.find("</script>", i); k = s.rfind("})();", 0, end)
page = os.path.join(SRC, "_capture_arms.html")
open(page, "w", encoding="utf-8").write(s[:k] + "\nwindow.__KLK={buildKnight:typeof buildKnight!=='undefined'?buildKnight:null,BODY3,ARMOR,ENGINE,GAME,BODY,PAINT,ARMS:typeof ARMS!=='undefined'?ARMS:null};\n" + s[k:])
sock = socket.socket(); sock.bind(("127.0.0.1", 0)); port = sock.getsockname()[1]; sock.close()
srv = subprocess.Popen([sys.executable, "-m", "http.server", str(port), "--bind", "127.0.0.1"], cwd=SRC, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
OUT = os.path.join(REPO, "Assets", "Luminar", "Art", "Arms")
os.makedirs(OUT, exist_ok=True)
JS = """async () => { const A=window.__KLK.ARMS; const out={}; for(const k of Object.keys(A.COL)){ const t=A.tex(k); out[k]={img:t.image.toDataURL('image/png'),col:A.COL[k]}; } return out; }"""
async def main():
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path=CHROME, args=["--use-gl=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"])
        pg = await b.new_page(viewport={"width": 800, "height": 600})
        await pg.goto(f"http://127.0.0.1:{port}/_capture_arms.html", wait_until="load", timeout=120000)
        await pg.wait_for_function("window.__KLK&&__KLK.ARMS", timeout=90000)
        await pg.wait_for_timeout(1500)
        r = await pg.evaluate(JS)
        import base64
        for k, v in r.items():
            open(os.path.join(OUT, f"arms_{k}.png"), "wb").write(base64.b64decode(v["img"].split(",", 1)[1]))
        json.dump({k: v["col"] for k, v in r.items()}, open(os.path.join(OUT, "arms_colours.json"), "w"), indent=1)
        print("arms:", ", ".join(sorted(r)))
        await b.close()
try:
    time.sleep(0.5); asyncio.run(main())
finally:
    srv.terminate(); os.remove(page)
