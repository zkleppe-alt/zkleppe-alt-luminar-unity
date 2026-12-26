# The hunt, on a phone

A small playable test of Luminar's hunt, campfire and cooking. Open `index.html` through a web server (or a githack link), phone on its side.

- `rules.js`: the rules alone (senses, wind, arrows, the pan, Esau's marks). `Assets/Luminar/Scripts/LuminarHuntRules.cs` is the same thing in C#; change one, change the other. With the same random numbers they give the same hunt to six decimal places.
- `game.js`: the wood, the knight, the camera, the buttons, the fire and its page.
- `beasts.js`: the animals, trees, bow, arrows and fire. `animals.js`: the stag and doe (Quaternius, CC0), made by `Tools/art/animals.py`.
- `predators.js`: the wolf (Quaternius, CC0), and the bear and fox reshaped from it, by `Tools/art/predators.py`. A bear warns, then charges and cannot turn once close; wolves circle and dart in one at a time; none comes near a lit fire. Their skins (kept apart in the save, `pelt`) are what the smithy asks for wolf, bear and fox cloaks. These rules are on the phone only so far; the C# has not been given them yet.
- `sound.js`: every sound, made in code. The knight is the surf test's (`../surf/knight.js`).
