# The Southern Sea

A relaxed sailing game for phone and computer: the trial version of what the player's boat will be in Unity. Open `index.html`.

- `rules.js`: everything that is *so*: the ship, the wind and gusts, the swell, the islands' shapes, the fish and the fight on the line. No drawing in it, so it can be carried to Unity line for line.
- `look.js`: draws it: sky, sea, coast, islands, ship and her parts, fish, dolphins, the whale, the knight at the wheel.
- `sound.js`: the surf game's sea, wind and tunes, and creaking timbers.
- `game.js`: hands, camera, deck, shore, fishing, harbour, chart, menu, saves.
- `deep_rules.js`: what's so under the water: the Coral Gardens' ground, gear, air, pearls and the twelve creatures. No drawing, for Unity too.
- `deep.js`: draws the reef, the creatures and the diver (the surf's wetsuit body, `../surf/suit.js`).
- `deep_wreck.js`: draws the Broken Ship (the Fair Havens): her rooms, cargo, log, bell and the eight who live aboard. Her rooms' walls, decks and doors are in `deep_rules.js`.
- `dragon.js`: the Sea Dragon, one long body that follows her own shoulders; used above the water and below.
- `deep_courts.js`: draws the Drowned Courts and the house after Solomon's, its lamps and doors, and carries him on the Sea Dragon. The prayer, its order and the words are the browser game's (`3dlumi/src/engine/deep.js`).
- `angler.js`: how he fishes: the cast, the wait, the strike, the fight and the catch. Every part of him is on a spring, his feet stay planted and both hands stay on a rod that bends. It decides nothing about the fish. In Unity the fishing should move this way too (Zak, December 30: "not so stiff").
- `yard.js`: the shipwright's yard, where she's given a body and a name and is built. The four bodies are the New Testament's four words for a boat (ΣΚΑΦΗ, ΠΛΟΙΑΡΙΟΝ, ΠΛΟΙΟΝ, ΝΑΥΣ) and are in `rules.js` with the word to learn at each place; in Unity the words should come from Old Man Mario's lessons.
- `coast.bin`, `coast.json`: Luminar's real south coast, Mistral, Tabor and Sunfall, cut from the Unity world by `Tools/world/sail_coast.py`. Every other island is new.

The Dark Eddy: the handbell from the Broken Ship calls the Sea Dragon, and she carries him down. In Unity it must be the player's own Steadfast companion, full grown.

## The companions aboard, in Unity (Zak, December 30; not built yet)

- **Steadfast** (Turtle, Tortoise, Sea Dragon) swims in the sea beside the ship, moving as it does now.
- **Grace** (Dove, Falcon, Great Dove) roosts at the top of the ship, and now and then takes off, circles and flies about before coming back to roost.
- **Faithful** (Cub, Young Lion, Lion) curls up on a bed near the bow.

For the build: every ship body needs a masthead roost and a bed by the bow, each clear of the sails, props and walking room, and sized for all three forms (the Great Dove and the Lion are full-size mounts). `LuminarCompanion` now sends the companion to the knight's heels and warps it there past 28 m, so aboard it needs a place on the ship to go to instead, and to go back to his heels when he steps ashore. `LuminarCompanionBody` has no curled-up or roosting pose yet.

The two surf breaks, Elim Point and the Outer Bank, open `../surf` with `?spot=...&from=sail`, and the gold comes home in `sail:purse`.

The ship is a stand-in until the artist draws one. His painted planks are on the deck.
