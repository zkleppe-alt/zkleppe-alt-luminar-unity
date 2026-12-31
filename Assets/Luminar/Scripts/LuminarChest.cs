using System.Collections;
using UnityEngine;

// A chest: E opens it (once; the save remembers). Inside: a small key, the great key, the map, the compass, gold or a draught.
public sealed class LuminarChest : MonoBehaviour
{
    public enum Contents { SmallKey, BossKey, Map, Compass, Gold, Potion, AidenBlade, MiriamArmour, CalebGauntlets, DeborahHelm, JosiahCloak, LydiaRing, GideonSword, RuthShield, SamuelBow, MichaelArmour }
    public string dungeon = "cata0";
    public string id;
    public Contents contents;
    public int gold = 20;
    public Transform lid;
    [TextArea] public string[] lines;        // said on opening (a default for each kind if empty)
    public bool Opened => LuminarDungeon.Has(dungeon, "chest:" + id);
    float u;

    void OnEnable() { LuminarGame.Applied += Snap; Snap(); }
    void OnDisable() => LuminarGame.Applied -= Snap;
    void Snap() { u = Opened ? 1f : 0f; Pose(); }
    void Update() { float target = Opened ? 1f : 0f; if (u != target) { u = Mathf.MoveTowards(u, target, Time.deltaTime * 1.6f); Pose(); } }
    void Pose() { if (lid != null) lid.localRotation = Quaternion.Euler(-105f * (u * u * (3f - 2f * u)), 0, 0); }

    public void Open(LuminarInteractor actor)
    {
        if (Opened) return; LuminarSounds.Play("chestOpen", 0.8f);
        var knight = actor.GetComponent<LuminarKnight>();
        string title; string[] say;
        switch (contents)
        {
            case Contents.SmallKey:
                LuminarDungeon.Set(dungeon, "key:" + id);
                title = "A small key";
                say = new[] { "A small iron key, worn smooth by the brothers' hands.", $"It opens one locked door down here. (Small keys: {LuminarDungeon.SmallKeys(dungeon)})" };
                break;
            case Contents.BossKey:
                LuminarDungeon.Set(dungeon, "bosskey");
                title = "The great key";
                say = new[] { "Heavy, gold, and warm to the touch. A crook and a cross are cut into its bow.", "It opens the great doors at the head of the grand stair." };
                break;
            case Contents.Map:
                LuminarDungeon.Set(dungeon, "map");
                title = "The brothers' map";
                say = new[] { "A map of the catacombs, drawn on calfskin in a careful hand.", "Every hall and crypt is on it now. Tab to look." };
                break;
            case Contents.Compass:
                LuminarDungeon.Set(dungeon, "compass");
                title = "The compass";
                say = new[] { "An old brass compass. Its needle shivers toward things hidden.", "On the map (Tab) it marks every chest not yet opened, and the great doors." };
                break;
            case Contents.AidenBlade:
                LuminarStory.SetFlag("gear:aiden-blade");
                if (knight != null) { LuminarProgress.Recalc(knight); gold = LuminarProgress.AddGold(knight, gold); }
                title = "Lumin Aiden's blade";
                say = new[] { "His own sword, laid in the chest at the foot of the altar, the edge kept bright all these years.", $"“Take it, knight. I have the Word now; I need the blade less than you.” (+6 attack, +{gold} gold)" };
                break;
            case Contents.MiriamArmour:
                LuminarStory.SetFlag("gear:miriam-armour");
                if (knight != null) { LuminarProgress.Recalc(knight); gold = LuminarProgress.AddGold(knight, gold); }
                title = "Miriam's Breastplate";
                say = new[] { "Her own breastplate, the one she forged, laid at the altar's foot. There are dents in it from every blow she ever took alone.", $"“Wear it, knight, as a gift. Let someone help you buckle it.” (+8 defence, +8 health, +{gold} gold)" };
                break;
            case Contents.CalebGauntlets:
                LuminarStory.SetFlag("gear:caleb-gauntlets");
                if (knight != null) { LuminarProgress.Recalc(knight); gold = LuminarProgress.AddGold(knight, gold); }
                title = "Caleb's Gauntlets";
                say = new[] { "His gauntlets, laid at the altar's foot: worn bright across the knuckles from twenty years of turning ledger pages.", $"“Take them, knight. Let your hands do what mine forgot: hold on to people, not to numbers.” (+4 attack, +4 defence, +{gold} gold)" };
                break;
            case Contents.DeborahHelm:
                LuminarStory.SetFlag("gear:deborah-helm");
                if (knight != null) { LuminarProgress.Recalc(knight); gold = LuminarProgress.AddGold(knight, gold); }
                title = "Deborah's Helm";
                say = new[] { "Her helm, laid at the altar's foot, a lamp worked into the brow in brass.", $"“Wear it, knight, and look inward first. The enemy you watch for at the wall is not the worst of them.” (+5 defence, +10 health, +{gold} gold)" };
                break;
            case Contents.JosiahCloak:
                LuminarStory.SetFlag("gear:josiah-cloak");
                if (knight != null) { LuminarProgress.Recalc(knight); gold = LuminarProgress.AddGold(knight, gold); }
                title = "Josiah's Cloak";
                say = new[] { "His cloak, laid at the altar's foot: caravan wool, sun-faded olive, a little bronze mirror sewn at the clasp.", $"“Wear it, knight, over your plate. It kept the sun off me across forty years of sand; let it remind you whose light you carry.” (+6 defence, +12 health, +{gold} gold)" };
                break;
            case Contents.LydiaRing:
                LuminarStory.SetFlag("gear:lydia-ring");
                if (knight != null) { LuminarProgress.Recalc(knight); gold = LuminarProgress.AddGold(knight, gold); }
                title = "Lydia's Ring";
                say = new[] { "Her ring, laid at the altar's foot: plain gold, warm from the altar-candle, a coil of rope cut round it.", $"“Wear it, knight. The abbot put it on my hand the night I was pardoned, and I never once let myself believe it. Believe it for me.” (+3 attack, +4 defence, +15 health, +{gold} gold)" };
                break;
            case Contents.GideonSword:
                LuminarStory.SetFlag("gear:gideon-sword");
                if (knight != null) { LuminarProgress.Recalc(knight); gold = LuminarProgress.AddGold(knight, gold); }
                title = "Gideon's Sword";
                say = new[] { "His sword, laid at the altar's foot: plain steel, the grip bound in leather gone dark with handling, a ram's horn cut on the pommel. It is cool to the touch.", $"“Take it, knight. I swung it loudest of anyone in the valley. Swing it when you're sent, and not before.” (+12 attack in place of Aiden's +6, +{gold} gold)" };
                break;
            case Contents.RuthShield:
                LuminarStory.SetFlag("gear:ruth-shield");
                if (knight != null) { LuminarProgress.Recalc(knight); gold = LuminarProgress.AddGold(knight, gold); }
                title = "The Captain's Buckler";
                say = new[] { "The guard captain's buckler, laid at the altar's foot: round, oak under iron, the king's cross on it worn almost away where Ruth's arm rested ten years at a door.", $"“Wear it on your arm, knight, with the shield I gave you in the crypt. And hold them both over someone.” (+7 defence, +12 health, +{gold} gold)" };
                break;
            case Contents.SamuelBow:
                LuminarStory.SetFlag("gear:samuel-bow");
                if (knight != null) { LuminarProgress.Recalc(knight); gold = LuminarProgress.AddGold(knight, gold); }
                title = "Samuel's Bow";
                say = new[] { "His bow, unstrung, laid at the altar's foot: yew, dark with handling, a little lamp carved at the grip.", $"“Carry it, knight. The enemy is real; keep your distance from it, and never stop to admire its shape.” (+5 attack, +10 health, +{gold} gold)" };
                break;
            case Contents.MichaelArmour:
                LuminarStory.SetFlag("gear:michael-armour");
                if (knight != null) { LuminarProgress.Recalc(knight); gold = LuminarProgress.AddGold(knight, gold); }
                title = "Michael's Armour";
                say = new[] { "His armour, laid at the altar's foot: gate-plate, dented on every piece, a little gold trumpet worked over the heart.", $"“Wear it, knight, over Miriam's work. I wore it twenty years as if the end were mine to hold up. Wear it lighter than I did.” (Armour: +14 defence, +20 health in all, +{gold} gold)" };
                break;
            case Contents.Potion:
                if (knight != null) knight.potions++;
                title = "A healing draught";
                say = new[] { "A stoppered flask, still good. (+1 healing draught)" };
                break;
            default:
                if (knight != null) gold = LuminarProgress.AddGold(knight, gold);
                title = $"{gold} gold";
                say = new[] { $"Coins, old ones, with the shepherds' crook stamped on them. (+{gold} gold)" };
                break;
        }
        LuminarDungeon.Set(dungeon, "chest:" + id);
        if (knight != null) LuminarFx.Pop(knight.gameObject, title, LuminarFx.Gold, false);
        actor.Say(title, lines != null && lines.Length > 0 ? lines : say);
    }
}
