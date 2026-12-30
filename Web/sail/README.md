# The Southern Sea

A relaxed sailing game for phone and computer: the trial version of what the player's boat will be in Unity. Open `index.html`.

- `rules.js`: everything that is *so*: the ship, the wind and gusts, the swell, the islands' shapes, the fish and the fight on the line. No drawing in it, so it can be carried to Unity line for line.
- `look.js`: draws it: sky, sea, coast, islands, ship and her parts, fish, dolphins, the whale, the knight at the wheel.
- `sound.js`: the surf game's sea, wind and tunes, and creaking timbers.
- `game.js`: hands, camera, deck, shore, fishing, harbour, chart, menu, saves.
- `deep_rules.js`: what's so under the water: the Coral Gardens' ground, gear, air, pearls and the twelve creatures. No drawing, for Unity too.
- `deep.js`: draws the reef, the creatures and the diver (the surf's wetsuit body, `../surf/suit.js`).
- `deep_wreck.js`: draws the Broken Ship (the Fair Havens): her rooms, cargo, log, bell and the eight who live aboard. Her rooms' walls, decks and doors are in `deep_rules.js`.
- `coast.bin`, `coast.json`: Luminar's real south coast, Mistral, Tabor and Sunfall, cut from the Unity world by `Tools/world/sail_coast.py`. Every other island is new.

Marked on the chart but not built yet: the Drowned Courts under the Dark Eddy (only the Sea Dragon companion can go down), and surfing (the Outer Bank, Elim Point).

The ship is a stand-in until the artist draws one. His painted planks are on the deck.
