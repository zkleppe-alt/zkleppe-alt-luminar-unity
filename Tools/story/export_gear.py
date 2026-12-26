"""Export the gear, the shops' wares and the draughts for Unity (Resources/Story/gear.json), from the browser game's
systems.json (EQUIP, SHOP_ITEMS, POTIONS: KLK's own numbers and prices), read-only on 3dlumi.

The Unity build's own gifts from the ten generals keep their Unity numbers (they were tuned with the fights) and become
gear in slots like the rest: the general's blade, Gideon's sword, Ruth's buckler, Miriam's breastplate, Michael's armour,
Deborah's helm, Caleb's gauntlets, Josiah's cloak, Lydia's ring, Samuel's bow. The old "gear:..." flags in a save are
turned into them (LuminarGear.Migrate).
Slots: weapon, shield, helm, body, legs, hands, cloak, ring, bow. KLK's "type" (light/heavy) and "special" are kept for
the combat revamp; the fights don't use them yet.
    python3 export_gear.py   ->   Assets/Luminar/Resources/Story/gear.json
"""
import json, os
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
SYS = json.load(open("/home/claude/zkleppe-alt/3dlumi/src/data/systems.json"))
EQ, SHOP, POT = SYS["EQUIP"], SYS["SHOP_ITEMS"], SYS["POTIONS"]
items = []
def add(id_, name, slot, price=0, atk=0, defence=0, hp=0, crit=0.0, note="", kind="gear", heal=0, type_="", special="", suit="", gift=False, sold=""):
    items.append(dict(id=id_, name=name, slot=slot, price=price, atk=atk, defence=defence, hp=hp, crit=round(crit, 3), note=note, kind=kind,
                      heal=heal, type=type_, special=special, suit=suit, gift=gift, sold=sold))
# the shops' arms and armour, KLK's numbers; plate and the greatsword the smiths make once Crystalpeak is free (KLK finds them in chests)
SMITH_EXTRA = {"greatsword": 220, "platemail": 280, "plate_helm": 95, "plate_legs": 120, "tower": 110}
LATE = {"greatsword", "platemail", "plate_helm", "plate_legs", "tower"}
for k in ["shortsword", "ironsword", "warhammer", "greatsword", "leather", "leather_cap", "leather_legs", "buckler",
          "chainmail", "chain_coif", "chain_legs", "kite", "platemail", "plate_helm", "plate_legs", "tower"]:
    e = EQ[k]; price = SHOP[k]["price"] if k in SHOP else SMITH_EXTRA[k]
    bits = []
    if e.get("atk"): bits.append(f"+{e['atk']} attack")
    if e.get("def"): bits.append(f"+{e['def']} defence")
    if e.get("maxHp"): bits.append(f"+{e['maxHp']} health")
    if e.get("crit"): bits.append(f"+{round(e['crit'] * 100)}% crit")
    add(k, e["name"], e["slot"], price, e.get("atk", 0), e.get("def", 0), e.get("maxHp", 0), e.get("crit", 0.0), ", ".join(bits),
        type_=e.get("type", ""), special=e.get("special", ""), suit=e.get("suit", ""),
        sold="smith:late" if k in LATE else "smith,store" if k in ("shortsword", "leather", "leather_cap", "leather_legs", "buckler") else "smith")
# the generals' gifts (Unity's numbers)
for (id_, name, slot, atk, d, hp, note) in [
    ("blade_aiden", "General Aiden's blade", "weapon", 6, 0, 0, "His own sword, kept bright all those years."),
    ("sword_gideon", "Gideon's Sword", "weapon", 12, 0, 0, "Plain steel, a ram's horn on the pommel. Swing it when you're sent, and not before."),
    ("shield_ruth", "The Captain's Buckler", "shield", 0, 7, 12, "Ruth's, oak under iron, the cross worn where her arm rested."),
    ("armor_miriam", "Miriam's Breastplate", "body", 0, 8, 8, "Forged by the General of Ironhold; given, not earned."),
    ("armor_michael", "Michael's Armour", "body", 0, 14, 20, "Gate-plate over Miriam's breastplate, a gold trumpet over the heart."),
    ("helm_deborah", "Deborah's Helm", "helm", 0, 5, 10, "A lamp worked into the brow: look inward first."),
    ("gaunt_caleb", "Caleb's Gauntlets", "hands", 4, 4, 0, "Worn bright from twenty years of ledgers; given back to hold people."),
    ("cloak_josiah", "Josiah's Cloak", "cloak", 0, 6, 12, "Caravan wool over your plate; a little bronze mirror at the clasp."),
    ("ring_lydia", "Lydia's Ring", "ring", 3, 4, 15, "Plain gold, a coil of rope cut round it: pardoned in full, nothing owing."),
    ("bow_samuel", "Samuel's Bow", "bow", 5, 0, 10, "Yew, unstrung, a lamp carved at the grip.")]:
    add(id_, name, slot, 0, atk, d, hp, 0.0, note, gift=True)
# the knight's own, from the start
add("rusty", "Rusty old sword", "weapon", note="It has seen better days.")
add("knight_shield", "The knight's shield", "shield", note="Blue, with the gold cross.")
add("knight_plate", "Knight's plate over mail", "body", note="The cape, the plume, the crosses front and back.")
add("knight_helm", "The knight's helm", "helm", note="Plumed, and dented once or twice.")
# draughts and food (healing draughts are the knight's own count; the rest are carried)
add("potion", POT["potion"]["name"].replace("Potion", "Draught"), "", SHOP["potion"]["price"], note="+40 health (Q / RB in a fight)", kind="potion", heal=40, sold="inn,store,smith")
add("bread", SHOP["bread"]["name"], "", SHOP["bread"]["price"], note="+15 health", kind="food", heal=15, sold="inn,store")
add("greaterPotion", "Greater Healing Draught", "", SHOP["greaterPotion"]["price"], note="+100 health", kind="potion", heal=100, sold="store")
add("elixir", POT["elixir"]["name"], "", SHOP["elixir"]["price"], note="all your health", kind="potion", heal=9999, sold="store")
# weapons go by the forge's rule (LuminarForgeRules): a kind, how good its metal is, and what it looks like (metal 0..4, look bits); no flat attack.
# The generals' swords are as good as light stone, and each has something of its own (Zak, Dec 2026). The shops' keep their little crit.
ARMS = {"rusty": ("sword", 0.92, -1, 0, "", "It has seen better days."),
        "shortsword": ("sword", 0.96, 2, 0, "", "A plain little blade, quick in the hand. +2% crit"),
        "ironsword": ("sword", 1.00, 2, 1, "", "Good iron, well balanced. +3% crit"),
        "warhammer": ("hammer", 1.08, 3, 0, "", "Two hands, slow, and the hardest blow there is."),
        "greatsword": ("longsword", 1.08, 3, 16, "", "A steel longsword: three cuts in a row, or hold for a great cut. +4% crit"),
        "blade_aiden": ("sword", 1.16, 3, 6, "mend", "His own sword, as keen as light stone. A demon felled gives you back 8 health."),
        "sword_gideon": ("sword", 1.16, 3, 5, "sent", "A ram's horn on the pommel, as keen as light stone. Swing it when you're sent: 25% harder on a foe that reels.")}
for i in items:
    i.update(arm="", quality=0.0, metal=-1, look=0, boost="")
    if i["id"] in ARMS: i["atk"] = 0; i["arm"], i["quality"], i["metal"], i["look"], i["boost"], i["note"] = ARMS[i["id"]]
# the forge's materials (Zak's plan, Dec 2026): bought and sold at the anvil's own stall, not in the shops; forge_peak is only ever found
for (id_, name, note) in [("timber", "Timber", "for the forge: wood"), ("scrap_iron", "Scrap iron", "for the forge: rusty, but it'll serve"), ("iron", "Iron", "for the forge"),
                          ("steel", "Steel", "for the forge"), ("forge_peak", "Light stone", "for the forge: fallen from the sky, and faintly glowing. Found where stars have come down, and deep in the mines")]:
    add(id_, name, "", 0, note=note, kind="raw")
# what was added to gear.json since by other hands (the hunt's bow, meat and pantry) stays
GEAR = os.path.join(ROOT, "Assets", "Luminar", "Resources", "Story", "gear.json"); mine = {i["id"] for i in items}
items += [i for i in json.load(open(GEAR, encoding="utf-8"))["items"] if i["id"] not in mine]
json.dump(dict(items=items, slots=["weapon", "shield", "helm", "body", "legs", "hands", "cloak", "ring", "bow"]),
          open(os.path.join(ROOT, "Assets", "Luminar", "Resources", "Story", "gear.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(items), "items")
print([(i["id"], i["price"]) for i in items if i["kind"] != "gear"])
